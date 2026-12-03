using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Connection;
using QQBot.Official.Net.Models.Events;

namespace QQBot.Official.Net;

public sealed partial class BotClient
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private const int MaxRawMessageBytes = 1024 * 1024; // SDK 的单条文本上限，不是网关协议限制。

    /// <summary>同一应用的套接字之间保留的内存检查点，不包含凭据；序号的更新由实例的生命周期锁保护。</summary>
    /// <param name="id">READY 确认的 session_id。</param>
    /// <param name="latest">最近一次完成 SDK 派发的事件序号。</param>
    /// <param name="mask">首次 Identify 的订阅掩码。</param>
    /// <param name="partition">首次 Identify 独享的分片参数。</param>
    private sealed class ResumeCheckpoint(string id, long? latest, uint mask, int[] partition)
    {
        internal readonly string session_id = id;
        internal long? seq = latest;
        internal readonly uint intents = mask;
        internal readonly int[] shard = partition;
    }

    /// <summary>
    /// 接收已连接网关的原始 UTF-8 文本，直到对端关闭、出错或取消。不解析 JSON、不发送业务消息。
    /// 一个客户端同时只允许一个接收循环；调用方不可同时读取该套接字，且仍负责释放它。
    /// 订阅应在本方法调用前注册。接收结束时通知一次断开；取消或接收失败时中止传输并抛出异常。
    /// </summary>
    /// <param name="socket">调用方拥有并负责释放的已打开连接。</param>
    /// <param name="cancellationToken">取消接收并中止此套接字的信号。</param>
    /// <returns>接收结束且已分发断开通知时结束的任务。</returns>
    /// <exception cref="ArgumentNullException">套接字为 null。</exception>
    /// <exception cref="InvalidOperationException">客户端已有启动或接收操作。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放或正在释放。</exception>
    /// <exception cref="OperationCanceledException">调用方取消了接收。</exception>
    /// <exception cref="BotGatewayException">接收失败，或输入不是允许大小内的有效 UTF-8 文本。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public async Task ListenAsync(WebSocket socket, CancellationToken cancellationToken = default)
    {
        if (socket is null) throw new ArgumentNullException(nameof(socket));
        lock (lifecycleGate) ReserveReceiver();
        try { await ReceiveLoopAsync(socket, cancellationToken).ConfigureAwait(false); }
        finally { lock (lifecycleGate) receiverReserved = false; }
    }

    /// <summary>重组并分发网关文本，退出时通知一次断开；托管会话发送 Identify 或 Resume，在 READY 或 RESUMED 后启动连接级心跳。</summary>
    /// <param name="socket">本次循环独占读取的连接。</param>
    /// <param name="cancellationToken">中止本次收发的取消信号。</param>
    /// <param name="session">由托管启动创建并释放的会话；低层监听不传入会话，不自动发送。</param>
    /// <returns>关闭、取消或故障时结束的接收任务。</returns>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    private async Task ReceiveLoopAsync(WebSocket socket, CancellationToken cancellationToken,
        GatewaySession? session = null)
    {
        using var cancelSession = session is null ? default : cancellationToken.Register(session.CancelSession);
        var receiveToken = session?.ReceiveToken ?? cancellationToken;
        int aborted = 0;
        using var abortOnCancel = receiveToken.Register(() => TryAbortOnce(socket, ref aborted));
        var disconnected = new DisconnectionEventArgs(false, null, null);
        try
        {
            try
            {
                var closeFrame = await ReadUntilCloseAsync(socket, session, receiveToken).ConfigureAwait(false);
                if (closeFrame is not null)
                {
                    disconnected = new DisconnectionEventArgs(true, closeFrame.CloseStatus, closeFrame.CloseStatusDescription);
                    if (session is not null) session.DiscardInvalidCheckpoint(closeFrame.CloseStatus);
                }
            }
            catch
            {
                // 接收端故障时先取消发送，再中止传输；不要把后续写入中止误报为最初的故障。
                session?.CancelHeartbeat();
                TryAbortOnce(socket, ref aborted);
                throw;
            }
            finally
            {
                // 不在心跳写入期间发送 Close。停止等待不会中止正常的关闭握手。
                if (session is not null) await session.StopHeartbeatAsync().ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            var closeStatus = disconnected.CloseStatus;
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await socket.CloseOutputAsync(closeStatus ?? (disconnected.ReceivedCloseFrame
                    ? WebSocketCloseStatus.Empty : WebSocketCloseStatus.NormalClosure), null, cancellationToken)
                    .ConfigureAwait(false);
            if (session is not null && closeStatus == (WebSocketCloseStatus)4013)
                throw new BotGatewayException("网关拒绝了无效订阅（4013）。");
            if (session is not null && closeStatus == (WebSocketCloseStatus)4014)
                throw new BotGatewayException("网关拒绝了未获授权的订阅（4014）。");
        }
        catch (BotGatewayException)
        {
            TryAbortOnce(socket, ref aborted);
            throw;
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            TryAbortOnce(socket, ref aborted);
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception)
        {
            TryAbortOnce(socket, ref aborted);
            // 不回显载荷、连接 URL、关闭原因或包含这些数据的底层异常。
            throw new BotGatewayException("WebSocket 接收失败，连接已断开。");
        }
        finally
        {
            Events.PublishDisconnected(this, disconnected);
        }
    }

    /// <summary>独占读取套接字，重组完整文本后先分发原文，再由托管会话处理协议。</summary>
    /// <param name="socket">本连接的套接字；本方法不释放它。</param>
    /// <param name="session">本次托管连接；低层监听传 null，只分发不解析。</param>
    /// <param name="cancellationToken">调用方取消或心跳故障时中止读取。</param>
    /// <returns>收到的关闭帧；网关要求重连而尚未收到关闭帧时为 null。</returns>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    private async Task<WebSocketReceiveResult?> ReadUntilCloseAsync(WebSocket socket, GatewaySession? session,
        CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[8192];
        using var message = new MemoryStream();
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken)
                .ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close) return result;
            cancellationToken.ThrowIfCancellationRequested();

            if (result.MessageType != WebSocketMessageType.Text)
                throw new BotGatewayException("当前网关监听只接受文本报文。");
            if (message.Length + result.Count > MaxRawMessageBytes)
                throw new BotGatewayException("网关报文超过 SDK 单条文本大小限制。");
            message.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage) continue;

            var text = StrictUtf8.GetString(message.GetBuffer(), 0, (int)message.Length);
            message.SetLength(0);
            Events.PublishReceived(this, text);
            if (session is not null)
            {
                await session.ProcessTextAsync(text).ConfigureAwait(false);
                if (session.EndRequested) return null;
            }
        }
    }

    /// <summary>一条托管连接的鉴权状态、最近序号和唯一心跳任务；不跨连接复用。</summary>
    /// <param name="owner">提供发送通知和本实例的心跳配置。</param>
    /// <param name="socket">由外层托管会话释放的连接。</param>
    /// <param name="token">本次交换的令牌；仅用于本次 Identify 或 Resume。</param>
    /// <param name="intents">本次订阅的固定掩码。</param>
    /// <param name="shard">本次托管连接独享的分片参数副本。</param>
    /// <param name="previous">恢复时使用同一实例保留的检查点，不含旧令牌。</param>
    /// <param name="onPayload">启动入口定义的协议流程；接收循环传入完整原文、共享的节点树及识别出的业务文本，并等待处理结束。</param>
    private sealed class GatewaySession(BotClient owner, WebSocket socket, AppAccessToken token, uint intents,
        int[] shard, ResumeCheckpoint? previous, Func<GatewaySession, string, JsonObject, GatewayDispatchEventArgs?, Task> onPayload) : IDisposable
    {
        // 发送故障必须能唤醒接收；而远端正常关闭只取消心跳，不因取消等待器而中止正常关闭握手。
        private readonly CancellationTokenSource receiveStop = new();
        private readonly CancellationTokenSource heartbeatStop = new();
        private readonly object sequenceGate = new();
        // 鉴权写入成功即清空令牌；检查点只存会话标识、序号和订阅，不留旧访问令牌。
        private AppAccessToken? authenticationToken = token;
        private int? heartbeat_interval;
        private string? session_id;
        private long? s = previous?.seq;
        // 心跳使用最新收到的 s；Resume 使用完成 SDK 派发的序号。两者不能在解析阶段一起更新。
        private long? lastProcessedDispatch = previous?.seq;
        private readonly object writeGate = new();
        private Task? pendingWrite;
        private bool stopping;
        private volatile bool interruptedWrite;
        private Task heartbeat = Task.CompletedTask;

        /// <summary>可由调用方或心跳故障唤醒的接收信号。</summary>
        internal CancellationToken ReceiveToken => receiveStop.Token;

        private bool AuthenticationSent => authenticationToken is null;
        internal bool EndRequested { get; private set; }

        /// <summary>解析已发布的文本，为心跳记录最新收到的序号，并让托管会话处理它；此时尚不推进恢复位置。</summary>
        /// <param name="text">已经发布给订阅者的一条完整原文。</param>
        /// <returns>本条报文的协议回调结束时完成，不等待整个会话或周期心跳结束。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 会话协议</see>。</remarks>
        internal Task ProcessTextAsync(string text)
        {
            JsonObject payload;
            GatewayDispatchEventArgs? message;
            try
            {
                if (JsonNode.Parse(text) is not JsonObject root) return Task.CompletedTask;
                payload = root;
                // JsonObject 延迟展开，先发现信封/事件体歧义，避免坏报文改变序号或中断接收。
                if (payload["d"] is JsonObject body) _ = body.Count;
                // 业务模型自行隔离坏字段；控制报文仍严格核验转义，不因坏数据推进会话。
                message = GatewayDispatchEventArgs.FromGateway(text, payload);
                if (message is null && text.IndexOf("\\u", StringComparison.Ordinal) >= 0)
                    ValidateUnicodeEscapes(payload);

                if (payload["s"] is JsonValue sequence && sequence.TryGetValue<long>(out var value))
                    lock (sequenceGate) s = value;
            }
            catch (JsonException) { return Task.CompletedTask; }
            catch (ArgumentException) { return Task.CompletedTask; } // 对象的重复键使映射不唯一。
            catch (InvalidOperationException) { return Task.CompletedTask; } // 无法解码的 Unicode 转义。

            // 分派在解析的 try/catch 之外，不能吞掉鉴权、发送或取消错误。
            return onPayload(this, text, payload, message);
        }

        /// <summary>SDK 已完成本次事件的分发（含原文订阅）；只在此时提交恢复位置，不代表业务队列已持久化。</summary>
        /// <param name="payload">本次已确认、已发布或作为未建模原文接收的 Dispatch。</param>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html">WebSocket 恢复登录态</see>。</remarks>
        internal void CommitDispatchSequence(JsonObject payload)
        {
            if (!AuthenticationSent) return;
            if (payload["s"] is JsonValue sequence && sequence.TryGetValue<long>(out var value))
                lastProcessedDispatch = value;
            if (session_id is null && previous is null) return; // 尚未 READY，只在本连接暂记已处理的序号。
            lock (owner.lifecycleGate)
            {
                if (owner.disposal is not null) return;
                if (owner.checkpoint is { } confirmed) confirmed.seq = lastProcessedDispatch;
                else if (session_id is not null && previous is null)
                    owner.checkpoint = new ResumeCheckpoint(session_id, lastProcessedDispatch, intents, shard);
            }
        }

        /// <summary>未建模的有效事件已通过原文流交付；控制消息、缺少事件名或事件体的坏包、无效或重复的鉴权通知不冒充已处理事件。</summary>
        /// <param name="payload">未匹配正常鉴权或已建模业务分支的信封。</param>
        /// <returns>是有名称和事件体的其他 Dispatch 时为 true。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>。</remarks>
        internal static bool IsUnmodeledDispatch(JsonObject payload) =>
            HasOp(payload, 0) && payload["t"] is JsonValue t && t.TryGetValue<string>(out var name) &&
            !string.IsNullOrWhiteSpace(name) && name is not ("READY" or "RESUMED") && payload["d"] is JsonObject;

        /// <summary>访问属性名与字符串值，避免畸形 Unicode 转义更新连接状态。</summary>
        /// <param name="node">可能含有延迟解码转义的节点。</param>
        private static void ValidateUnicodeEscapes(JsonNode? node)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var property in obj) ValidateUnicodeEscapes(property.Value);
                    break;
                case JsonArray array:
                    foreach (var item in array) ValidateUnicodeEscapes(item);
                    break;
                case JsonValue value:
                    value.TryGetValue<string>(out _);
                    break;
            }
        }

        /// <summary>等待鉴权时识别首个 Hello，保存本连接的网关心跳间隔。</summary>
        /// <param name="payload">本次已解析的完整下行报文。</param>
        /// <returns>尚未发送 Identify 或 Resume 且 op 是整数 10 时为 true；间隔错误在确认会话时报告。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关 Hello</see>。</remarks>
        internal bool TryReadHello(JsonObject payload)
        {
            if (AuthenticationSent || !HasOp(payload, 10)) return false;
            if (payload["d"] is JsonObject d && d["heartbeat_interval"] is JsonValue raw &&
                raw.TryGetValue<int>(out var milliseconds))
                heartbeat_interval = milliseconds;
            return true;
        }

        /// <summary>核对 JSON 对象中的整数 op，不接受字符串或非整数表示。</summary>
        /// <param name="payload">一条已解析的完整下行报文。</param>
        /// <param name="expected">期望的网关操作码。</param>
        /// <returns>仅在 op 等于期望值时返回 true。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关协议</see>。</remarks>
        private static bool HasOp(JsonObject payload, int expected) =>
            payload["op"] is JsonValue op && op.TryGetValue<int>(out var value) && value == expected;

        /// <summary>收到 Hello 后，新会话发送 Identify、旧会话发送 Resume。发送成功即释放令牌，通知只发布按固定结构脱敏的副本。</summary>
        /// <returns>一条完整文本发送并发布通知后的任务；不表示已收到 READY 或 RESUMED。</returns>
        /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
        internal async Task SendAuthenticationAsync()
        {
            if (authenticationToken is null) return;
            var cancellationToken = ReceiveToken;
            cancellationToken.ThrowIfCancellationRequested();
            var frame = previous is null
                ? SerializeIdentify(authenticationToken.access_token)
                : SerializeResume(authenticationToken.access_token, previous.session_id, previous.seq!.Value);
            try
            {
                await socket.SendAsync(new ArraySegment<byte>(frame), WebSocketMessageType.Text, true, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // 传输异常可能包含整个出站报文，不能将其作为消息或内部异常暴露。
                throw new BotGatewayException(previous is null ? "WebSocket 发送 Identify 失败。" : "WebSocket 发送 Resume 失败。");
            }

            authenticationToken = null;
            var safeFrame = previous is null ? SerializeIdentify("[REDACTED]")
                : SerializeResume("[REDACTED]", "[REDACTED]", previous.seq!.Value);
            owner.Events.PublishSent(owner, StrictUtf8.GetString(safeFrame));
        }

        /// <summary>按同一 Identify 结构生成线上报文或脱敏通知，避免在报文中查找、替换令牌。</summary>
        /// <param name="accessToken">不带 QQBot 前缀的令牌；生成通知时必须传入固定脱敏占位符。</param>
        /// <returns>完整 UTF-8 JSON 文本的字节。</returns>
        /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
        private byte[] SerializeIdentify(string accessToken) =>
            JsonSerializer.SerializeToUtf8Bytes(new
            {
                op = 2,
                d = new { token = "QQBot " + accessToken, intents, shard, properties = new { } }
            });

        /// <summary>生成 Resume 的鉴权报文，线上和脱敏通知使用相同结构。</summary>
        /// <param name="accessToken">当前活跃的访问令牌，或脱敏占位。</param>
        /// <param name="session_id">待恢复的会话标识，或脱敏占位。</param>
        /// <param name="seq">服务器最近下发的派发序号，不是业务消息编号。</param>
        /// <returns>UTF-8 编码的 Resume 报文。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">恢复连接</see>。</remarks>
        private static byte[] SerializeResume(string accessToken, string session_id, long seq) =>
            JsonSerializer.SerializeToUtf8Bytes(new { op = 6, d = new { token = "QQBot " + accessToken, session_id, seq } });

        /// <summary>记录服务端重连要求或失效会话，让外层停止本次收发，不自动再连接。</summary>
        /// <param name="payload">完整的网关信封，不包括 WebSocket Close 帧。</param>
        /// <returns>识别出 op 7 或 op 9 时为 true。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关重连与恢复</see>。</remarks>
        internal bool EndOnGatewaySignal(JsonObject payload)
        {
            bool invalidSession = HasOp(payload, 9);
            if (!invalidSession && !HasOp(payload, 7)) return false;
            lock (owner.lifecycleGate)
            {
                if (invalidSession)
                {
                    owner.resumeRejected = true;
                    owner.checkpoint = null;
                }
                else owner.reconnectRequested = true;
            }
            EndRequested = true;
            return true;
        }

        /// <summary>官方明确禁止 Resume 的关闭码会废弃检查点；未收录的码不擅自解释。</summary>
        /// <param name="closeStatus">对端关闭帧中的可选状态码。</param>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/error-trace/websocket.html">WebSocket 错误码一览表</see>。</remarks>
        internal void DiscardInvalidCheckpoint(WebSocketCloseStatus? closeStatus)
        {
            if ((int?)closeStatus is 4001 or 4002 or 4006 or 4007 or >= 4010 and <= 4014 or >= 4900 and <= 4915)
                lock (owner.lifecycleGate) owner.checkpoint = null;
        }

        /// <summary>恢复鉴权发出后首次收到 RESUMED 时，按这次 Hello 重新启动周期心跳。</summary>
        /// <param name="payload">网关下发的派发信封。RESUMED 不要求 READY 的对象结构。</param>
        /// <returns>本次恢复首次得到确认时为 true。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">恢复连接</see>。</remarks>
        internal bool ConfirmResumed(JsonObject payload)
        {
            if (previous is null || !AuthenticationSent || session_id is not null || !HasOp(payload, 0) ||
                payload["t"] is not JsonValue name || !name.TryGetValue<string>(out var t) || t != "RESUMED" ||
                !(payload["d"] is JsonObject || payload["d"] is JsonValue body && body.TryGetValue<string>(out _)))
                return false;
            // 官方 RESUMED 的 d 可以是空字符串；它不是携带 session_id 的 READY 对象。
            session_id = previous.session_id;
            StartHeartbeat(GetHeartbeatSendIntervalMs());
            return true;
        }

        /// <summary>Identify 成功后确认本连接的第一个有效 READY，固定会话标识和心跳周期。</summary>
        /// <param name="text">对应本条网关信封的完整原文。</param>
        /// <param name="payload">本次已解析的完整下行报文。</param>
        /// <param name="interval">首次确认成功时为本连接的发送周期（毫秒），否则为零。</param>
        /// <returns>仅在首次确认时返回供事件与序列共享的 READY 参数；早到、无效或重复时为 null。</returns>
        /// <exception cref="BotGatewayException">Hello 未提供有效间隔，或换算结果超出上限。</exception>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">登录鉴权获得 Session</see>。</remarks>
        internal ReadyEventArgs? ConfirmFirstReady(string text, JsonObject payload, out int interval)
        {
            interval = 0;
            if (previous is not null || !AuthenticationSent || session_id is not null || !IsDispatch(payload, "READY")) return null;
            var ready = new ReadyEventArgs(text, payload);
            if (ready.SessionId is not { } id) return null;
            interval = GetHeartbeatSendIntervalMs();
            session_id = id;
            return ready;
        }

        /// <summary>识别指定的网关 Dispatch 事件，不把同名的非派发报文当作业务消息。</summary>
        /// <param name="payload">已解析的完整网关报文。</param>
        /// <param name="eventType">期望的、区分大小写的事件类型。</param>
        /// <returns>仅当 op 是整数 0、t 与期望类型一致、d 为对象时返回 true。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关 Payload</see>。</remarks>
        private static bool IsDispatch(JsonObject payload, string eventType) =>
            HasOp(payload, 0) && payload["t"] is JsonValue t && t.TryGetValue<string>(out var name) &&
            name == eventType && payload["d"] is JsonObject;

        /// <summary>确认 READY 或 RESUMED 时，用本连接的网关原始间隔和实例系数计算心跳周期。</summary>
        /// <returns>截去小数并应用 1000 毫秒下限后的周期。</returns>
        /// <exception cref="BotGatewayException">Hello 未给出有效间隔，或计算结果超出支持的上限。</exception>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">网关心跳</see>；系数与下限是 SDK 策略。</remarks>
        private int GetHeartbeatSendIntervalMs()
        {
            if (!heartbeat_interval.HasValue)
                throw new BotGatewayException("网关 Hello 未提供有效的 heartbeat_interval。");
            double scaled = heartbeat_interval.Value * owner.heartbeatIntervalRatio;
            if (scaled >= (double)int.MaxValue + 1)
                throw new BotGatewayException("网关心跳周期超出支持的毫秒范围。");
            // 极小的负乘积也必定落在下限，避免跨框架执行越界的浮点转整数。
            return scaled < int.MinValue ? 1000 : Math.Max(1000, (int)scaled);
        }

        /// <summary>首次确认 READY 或 RESUMED 后启动本连接的心跳，保存任务供接收循环结束时停止并等待。</summary>
        /// <param name="interval">本连接从 Hello 换算出的周期，单位毫秒。</param>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">网关心跳</see>。</remarks>
        internal void StartHeartbeat(int interval) => heartbeat = RunHeartbeatAsync(interval);

        /// <summary>立即发送 d 为 JSON null 的首包；之后每个周期携带本连接最新序号。写失败时唤醒接收循环。</summary>
        /// <param name="sendIntervalMs">已按本实例系数折算且不低于 1000 的毫秒间隔。</param>
        /// <returns>停止后完成的任务；若发送失败则保留心跳故障而不报告为接收取消。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">发送心跳 ACK</see>。</remarks>
        private async Task RunHeartbeatAsync(int sendIntervalMs)
        {
            var stop = heartbeatStop.Token;
            try
            {
                if (!await SendHeartbeatAsync(null, stop).ConfigureAwait(false)) return;
                while (true)
                {
                    try { await owner.delayAsync(sendIntervalMs, stop).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (stop.IsCancellationRequested) { return; }
                    long? latest;
                    lock (sequenceGate) latest = s;
                    if (!await SendHeartbeatAsync(latest, stop).ConfigureAwait(false)) return;
                }
            }
            catch (Exception)
            {
                receiveStop.Cancel();
                // 不回显底层传输异常中的地址或报文；外层等待本任务，保留此发送故障。
                throw new BotGatewayException("WebSocket 发送心跳失败。");
            }
        }

        /// <summary>写入一条网关心跳，成功后才发布这一包的原文。</summary>
        /// <param name="sequence">写入 d 的序号；首包或尚无有效序号时传 null。</param>
        /// <param name="stop">本连接停止心跳的信号。</param>
        /// <returns>已写入并发布时为 true；停止前未开始写入，或挂起的写入被停止中断时为 false。</returns>
        /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">发送心跳 ACK</see>。</remarks>
        private async Task<bool> SendHeartbeatAsync(long? sequence, CancellationToken stop)
        {
            byte[] frame = JsonSerializer.SerializeToUtf8Bytes(new { op = 1, d = sequence });
            Task write;
            lock (writeGate)
            {
                if (stopping) return false;
                pendingWrite = write = socket.SendAsync(new ArraySegment<byte>(frame), WebSocketMessageType.Text, true, stop);
            }
            try { await write.ConfigureAwait(false); }
            catch (Exception) when (interruptedWrite) { return false; }
            owner.Events.PublishSent(owner, StrictUtf8.GetString(frame));
            return true;
        }

        /// <summary>停止产生新心跳，同时取消等待中的发送或周期等待。</summary>
        internal void CancelHeartbeat()
        {
            lock (writeGate)
            {
                if (!stopping)
                {
                    stopping = true;
                    // 只把仍在进行的写认作被本次收尾中断；不能把先前已失败的写覆盖为取消。
                    interruptedWrite = pendingWrite is { IsCompleted: false };
                }
            }
            heartbeatStop.Cancel();
        }

        /// <summary>调用方取消或释放客户端时，先标记停止写，再中止挂起的接收。</summary>
        internal void CancelSession()
        {
            try { CancelHeartbeat(); }
            finally { receiveStop.Cancel(); }
        }

        /// <summary>停止并等待唯一的写任务；返回后才能答复关闭帧或发布断开通知。</summary>
        /// <returns>心跳任务完全退出后的结果；若尚未开始发送则立即完成。</returns>
        internal Task StopHeartbeatAsync()
        {
            CancelHeartbeat();
            return heartbeat;
        }

        /// <summary>在收发都结束后释放连接级取消源；套接字仍由外层启动流程释放。</summary>
        public void Dispose()
        {
            heartbeatStop.Dispose();
            receiveStop.Dispose();
        }
    }

    /// <summary>让取消与故障处理共享一次尽力中止操作；不以清理错误覆盖原始结果。</summary>
    /// <param name="socket">当前接收循环的套接字。</param>
    /// <param name="aborted">本次循环共享的原子标记；初值为 0，首次中止时置 1。</param>
    private static void TryAbortOnce(WebSocket socket, ref int aborted)
    {
        if (Interlocked.Exchange(ref aborted, 1) != 0) return;
        try { socket.Abort(); }
        catch (Exception) { /* 尽力中止，不覆盖接收或取消的原始结果。 */ }
    }
}
