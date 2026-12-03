using System.Net.Http;
using System.Net.WebSockets;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Connection;
using QQBot.Official.Net.Models.Events;

namespace QQBot.Official.Net;

/// <summary>QQ 官方机器人客户端。构造时不联网；订阅通知后用 <see cref="StartBot()"/> 启动，用 await using 释放。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
public sealed partial class BotClient : IAsyncDisposable
{
    private static BotClient? instance;

    /// <summary>调用方可以指定或清空的当前客户端；没有当前实例时为 null。读取它不会创建客户端或建立连接。</summary>
    /// <remarks>成功构造或接受一次托管启动时更新。停止不清空；开始释放时仅移除自身，不影响其他客户端。此引用不代表已连接或已鉴权。</remarks>
    public static BotClient? Instance
    {
        get => Volatile.Read(ref instance);
        set => Volatile.Write(ref instance, value);
    }

    private const double DefaultHeartbeatIntervalRatio = 0.8;
    private readonly double heartbeatIntervalRatio;
    private readonly Func<int, CancellationToken, Task> delayAsync;

    private readonly object lifecycleGate = new();
    private ManagedRun? activeRun;
    private Task completion = Task.CompletedTask;
    private Task? sessionEstablished;
    private ResumeCheckpoint? checkpoint;
    private bool resumeRejected;
    private bool reconnectRequested;
    private TimeSpan startupTimeout = TimeSpan.FromSeconds(30);
    private Task? disposal;
    private bool receiverReserved;

    /// <summary>本客户端的 HTTP 接口入口。多次读取返回同一对象；它始终使用本实例的凭据、传输和网关选项。</summary>
    public BotApiManager Api { get; }

    #region 构造与配置

    /// <summary>创建使用官方网关和可选 HTTP 传输的客户端；构造不会发送凭据。</summary>
    /// <param name="appId">QQ 机器人应用 ID。</param>
    /// <param name="clientSecret">QQ 机器人密钥。</param>
    /// <param name="httpClient">可选的调用方管理的 HTTP 客户端；其处理程序应禁用自动重定向和敏感数据日志。</param>
    /// <exception cref="ArgumentNullException">应用 ID 或密钥为 null。</exception>
    /// <exception cref="ArgumentException">应用 ID 或密钥为空白。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public BotClient(string appId, string clientSecret, HttpClient? httpClient)
        : this(appId, clientSecret, httpClient, OpenWebSocketAsync) { }

    /// <summary>使用自定义的 HTTP 和 WebSocket 传输；连接委托失败时应自行释放尚未返回的资源。</summary>
    /// <param name="appId">QQ 机器人应用 ID。</param>
    /// <param name="clientSecret">交换访问令牌所需的应用密钥，不应记入日志。</param>
    /// <param name="httpClient">由调用方管理的 HTTP 客户端；为 null 时使用 SDK 的共享客户端。</param>
    /// <param name="connectWebSocket">根据发现的 WSS 地址和取消信号打开套接字的委托。</param>
    /// <exception cref="ArgumentNullException">应用 ID、密钥或连接委托为 null。</exception>
    /// <exception cref="ArgumentException">应用 ID 或密钥为空白。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>。</remarks>
    public BotClient(string appId, string clientSecret, HttpClient? httpClient,
        Func<Uri, CancellationToken, Task<WebSocket>> connectWebSocket)
        : this(appId, clientSecret, httpClient, connectWebSocket, Task.Delay) { }

    /// <summary>使用通用接入点、自定义传输和指定的心跳系数创建客户端。</summary>
    /// <param name="appId">QQ 机器人应用 ID。</param>
    /// <param name="clientSecret">QQ 机器人密钥。</param>
    /// <param name="httpClient">调用方管理的 HTTP 客户端；可为 null。</param>
    /// <param name="connectWebSocket">打开网关连接的委托；为 null 时使用 SDK 传输。</param>
    /// <param name="heartbeatIntervalRatio">本实例的心跳周期系数，须为有限数值。</param>
    /// <exception cref="ArgumentNullException">应用 ID 或密钥为 null。</exception>
    /// <exception cref="ArgumentException">应用 ID 或密钥为空白。</exception>
    /// <exception cref="ArgumentOutOfRangeException">系数不是有限数值。</exception>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>。</remarks>
    public BotClient(string appId, string clientSecret, HttpClient? httpClient,
        Func<Uri, CancellationToken, Task<WebSocket>>? connectWebSocket, double heartbeatIntervalRatio)
        : this(appId, clientSecret, httpClient, connectWebSocket, heartbeatIntervalRatio, useShardedEndpoint: false) { }

    /// <summary>创建客户端；每次握手独立使用该连接 Hello 的毫秒间隔和本实例的系数。</summary>
    /// <param name="appId">QQ 机器人应用 ID。</param>
    /// <param name="clientSecret">QQ 机器人密钥。</param>
    /// <param name="httpClient">可选的调用方管理的 HTTP 客户端。</param>
    /// <param name="connectWebSocket">可选的连接委托；省略时由 SDK 打开 WebSocket，托管连接由 SDK 释放。</param>
    /// <param name="heartbeatIntervalRatio">心跳周期系数，默认 0.8；乘积截去小数，周期至少为 1000 毫秒；零或负的计算结果也适用该下限。</param>
    /// <param name="useShardedEndpoint">为 true 时仅查询带分片信息的网关地址；默认仅查询通用地址。两种模式都只建立一条连接。</param>
    /// <exception cref="ArgumentNullException">应用 ID 或密钥为 null。</exception>
    /// <exception cref="ArgumentException">应用 ID 或密钥为空白。</exception>
    /// <exception cref="ArgumentOutOfRangeException">系数不是有限数值。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">网关心跳</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>。系数与立即首发是本 SDK 的策略。</remarks>
    public BotClient(string appId, string clientSecret, HttpClient? httpClient = null,
        Func<Uri, CancellationToken, Task<WebSocket>>? connectWebSocket = null,
        double heartbeatIntervalRatio = DefaultHeartbeatIntervalRatio, bool useShardedEndpoint = false)
        : this(appId, clientSecret, httpClient, connectWebSocket ?? OpenWebSocketAsync, Task.Delay, heartbeatIntervalRatio, useShardedEndpoint) { }

    /// <summary>注入每一周期的可取消等待，使离线测试精确控制网关会话的时序。</summary>
    /// <param name="appId">应用 ID。</param>
    /// <param name="clientSecret">应用密钥。</param>
    /// <param name="httpClient">调用方管理的 HTTP 客户端。</param>
    /// <param name="connectWebSocket">打开并移交网关连接的委托。</param>
    /// <param name="delayAsync">按毫秒等待的委托；取消时须及时退出。</param>
    /// <param name="heartbeatIntervalRatio">本实例的心跳周期系数。</param>
    /// <param name="useShardedEndpoint">是否用带分片信息的接口发现网关。</param>
    internal BotClient(string appId, string clientSecret, HttpClient? httpClient,
        Func<Uri, CancellationToken, Task<WebSocket>> connectWebSocket, Func<int, CancellationToken, Task> delayAsync,
        double heartbeatIntervalRatio = DefaultHeartbeatIntervalRatio, bool useShardedEndpoint = false)
    {
        if (double.IsNaN(heartbeatIntervalRatio) || double.IsInfinity(heartbeatIntervalRatio))
            throw new ArgumentOutOfRangeException(nameof(heartbeatIntervalRatio), "心跳周期系数必须为有限数值。");
        this.heartbeatIntervalRatio = heartbeatIntervalRatio;
        this.delayAsync = delayAsync ?? throw new ArgumentNullException(nameof(delayAsync));
        if (connectWebSocket is null) throw new ArgumentNullException(nameof(connectWebSocket));
        this.connectWebSocket = connectWebSocket;
        if (appId is null) throw new ArgumentNullException(nameof(appId));
        if (string.IsNullOrWhiteSpace(appId)) throw new ArgumentException("参数不能是空白。", nameof(appId));
        if (clientSecret is null) throw new ArgumentNullException(nameof(clientSecret));
        if (string.IsNullOrWhiteSpace(clientSecret)) throw new ArgumentException("参数不能是空白。", nameof(clientSecret));
        Api = new BotApiManager(this, appId, clientSecret, httpClient, useShardedEndpoint);
        MessageReceived = new ReceivedMessageStream(Events);
        Instance = this;
    }

    #endregion

    /// <summary>标准 .NET 事件入口；与同名观察序列共享同一次通知。</summary>
    public GatewayEvents Events { get; } = new();

    /// <summary>本客户端的入站消息视图：完整原文、首次确认的 READY 及识别出的四种业务文本。可用 <see cref="ReceivedMessageStream.OfType{T}"/> 只订阅一种，不包含发送或断开通知。</summary>
    public ReceivedMessageStream MessageReceived { get; }

    /// <summary>完整原始文本的热流，不重放历史；请在启动前订阅，用订阅句柄退订。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public IObservable<RawMessageEventArgs> RawMessageReceived => Events.ReceivedStream;

    /// <summary>成功发送报文的热流。与同名事件共享一份脱敏文本；不重放，不代表网关已确认。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public IObservable<RawMessageSentEventArgs> RawMessageSent => Events.SentStream;

    /// <summary>每个实际接收循环退出时发布一次；同一客户端再次连接时可沿用原订阅。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public IObservable<DisconnectionEventArgs> DisconnectionHappened => Events.DisconnectedStream;

    /// <summary>本实例还持有有效 READY 的 session_id 和最近完成 SDK 派发的序号，可在上一次连接结束后尝试恢复；不保证网关仍接受该会话。</summary>
    public bool CanResume { get { lock (lifecycleGate) return disposal is null && checkpoint?.seq is not null; } }

    /// <summary>本轮收到 Invalid Session (op 9)，不得继续使用原会话；下一次显式启动时重置。</summary>
    public bool ResumeRejected { get { lock (lifecycleGate) return resumeRejected; } }

    /// <summary>本轮收到网关 Reconnect (op 7)；下一次显式启动时重置。</summary>
    public bool ReconnectRequested { get { lock (lifecycleGate) return reconnectRequested; } }

    /// <summary>最近一次托管启动收到 READY 或 RESUMED 时完成。提前断开则报告故障或取消，与只等握手的启动任务不同。</summary>
    /// <exception cref="InvalidOperationException">实例尚未开始过托管连接。</exception>
    public Task SessionEstablished
    {
        get { lock (lifecycleGate) return sessionEstablished ?? throw new InvalidOperationException("尚未启动网关连接。"); }
    }

    /// <summary>每次托管启动对令牌交换、发现及握手共用的超时；默认 30 秒。在启动时取快照，不限制已连接会话的在线时长。</summary>
    /// <exception cref="ArgumentOutOfRangeException">超时少于一毫秒或超过 Int32.MaxValue 毫秒。</exception>
    public TimeSpan StartupTimeout
    {
        get { lock (lifecycleGate) return startupTimeout; }
        set
        {
            if (value.TotalMilliseconds < 1 || value.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value));
            lock (lifecycleGate) startupTimeout = value;
        }
    }

    /// <summary>使用同一实例保存的 session_id 和序号重新发现网关、握手，并在 Hello 后发送 Resume。不自动重试或退回 Identify。</summary>
    /// <returns>本次握手完成并安排接收时结束；用 <see cref="SessionEstablished"/> 等待 RESUMED。</returns>
    /// <exception cref="InvalidOperationException">不存在带序号的可恢复会话，或旧连接尚未结束。</exception>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">官方网关恢复流程</see>。</remarks>
    public Task ResumeBot() => StartGatewaySession(resume: true, 0, null);

    /// <summary>
    /// 使用三项基础订阅和分片 [0,1] 启动；请先订阅收发报文和断开通知。
    /// <para>完整流程见 <see cref="StartBot(IEnumerable{Intent}, int[])"/>：① 换取令牌 → ② 查询 WSS 地址 → ③ 完成 WebSocket 握手 → ④ 安排后台接收。到此启动成功，不等待网关鉴权。</para>
    /// <para>后台会话随报文推进：⑤ 处理完整 Hello → ⑥ 发送一次 Identify → ⑦ 确认首次有效 READY → ⑧ 启动心跳。使用 <see cref="Completion"/> 等待会话结束。</para>
    /// 同一客户端不允许并发启动或监听；调用 <see cref="StopAsync"/> 停止后可以显式重启。
    /// </summary>
    /// <exception cref="InvalidOperationException">客户端已在启动或接收中。</exception>
    /// <exception cref="OperationCanceledException">启动阶段被 StopAsync 或 DisposeAsync 中断；启动后的取消通过 Completion 报告。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放或正在释放。</exception>
    /// <exception cref="BotAuthenticationException">无法交换有效令牌，未建立连接。</exception>
    /// <exception cref="BotGatewayException">启动超时（包括令牌交换阶段），或网关发现被拒绝、返回无效地址、握手失败等连接错误。</exception>
    /// <returns>仅表示本次启动完成的任务；后续收发及断开结果由 <see cref="Completion"/> 报告。</returns>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
    public Task StartBot()
    {
        try { return StartBot([Intent.GUILDS, Intent.GUILD_MEMBERS, Intent.PUBLIC_GUILD_MESSAGES]); }
        // 无参重载一向通过返回的任务报告释放错误，不在调用点同步抛出。
        catch (ObjectDisposedException error) { return Task.FromException(error); }
    }

    /// <summary>
    /// 仅按传入的类别启动，空集合表示掩码 0，不额外添加基础订阅。
    /// 首次联网前即固定掩码和本连接的分片参数；本方法在 Hello 后发送 Identify 并替换旧恢复上下文。要续传旧会话请显式使用 <see cref="ResumeBot"/>。
    /// 第 1～4 步建立连接并安排接收后，启动任务即完成；第 5～8 步只随本连接的下行报文触发，不等待 READY。
    /// 收到已订阅的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人文本</see>时另行发布业务通知。
    /// </summary>
    /// <param name="intents">本次订阅集合，集合和元素均不得为 null。</param>
    /// <param name="shard">本连接的 [分片编号, 总片数]；省略或传 null 时发送 [0,1]。SDK 不会自动创建其他分片连接。</param>
    /// <returns>网关连接已打开且已安排接收时完成的启动任务；后续会话结果见 <see cref="Completion"/>。</returns>
    /// <exception cref="ArgumentNullException">订阅集合为 null。</exception>
    /// <exception cref="ArgumentException">订阅集合含有 null 元素，或 shard 不是两个整数、总片数非正、编号不在 0 至总片数减一之间。</exception>
    /// <exception cref="InvalidOperationException">已有启动或接收操作。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放或正在释放。</exception>
    /// <exception cref="OperationCanceledException">启动期间被 StopAsync 或 DisposeAsync 中断。</exception>
    /// <exception cref="BotAuthenticationException">无法交换有效令牌。</exception>
    /// <exception cref="BotGatewayException">启动超时、网关发现失败或握手未建立连接。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
    public Task StartBot(IEnumerable<Intent> intents, int[]? shard = null)
    {
        ThrowIfDisposed();
        if (intents is null) throw new ArgumentNullException(nameof(intents));
        var fixedShard = SnapshotShard(shard);
        uint mask = 0;
        foreach (var intent in intents)
        {
            if (intent is null) throw new ArgumentException("订阅集合不能含有 null 元素。", nameof(intents));
            mask |= intent.Mask;
        }
        return StartGatewaySession(resume: false, mask, fixedShard);
    }

    /// <summary>启动一次显式新建或恢复。依次交换令牌、发现网关、握手、安排接收；只在 Hello 之后选择一种鉴权。</summary>
    /// <param name="resume">是否选择同一实例前次会话的恢复上下文。</param>
    /// <param name="mask">新建会话的订阅掩码；恢复时沿用检查点。</param>
    /// <param name="shard">新建会话已校验的分片；恢复时沿用检查点。</param>
    /// <returns>握手并安排后台接收后完成的任务。主动停止和握手超时均会结束对应等待。</returns>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">鉴权与恢复</see>。</remarks>
    private Task StartGatewaySession(bool resume, uint mask, int[]? shard)
    {
        ManagedRun run;
        ResumeCheckpoint? previous;
        TimeSpan timeout;
        lock (lifecycleGate)
        {
            ThrowIfDisposed();
            previous = resume ? checkpoint : null;
            if (resume && previous?.seq is null)
                throw new InvalidOperationException("没有可恢复的网关会话或序号。");
            try { ReserveReceiver(); }
            catch (InvalidOperationException error) { return Task.FromException(error); }
            if (!resume) checkpoint = null;
            resumeRejected = reconnectRequested = false;
            timeout = startupTimeout;
            run = new ManagedRun();
            activeRun = run;
            completion = run.SessionCompleted.Task;
            sessionEstablished = run.Established.Task;
            Instance = this;
        }

        _ = RunConnectionAsync();
        return run.StartupCompleted.Task;

        // 启动方只等第 4 步；这里继续等接收结束，再归还套接字和本次会话占用。
        async Task RunConnectionAsync()
        {
            WebSocket? socket = null;
            Exception? error = null;
            try
            {
                AppAccessToken? token;
                using (var startup = CancellationTokenSource.CreateLinkedTokenSource(run.Lifetime.Token))
                {
                    startup.CancelAfter(timeout);
                    try
                    {
                        // 这次取得的令牌用于查询网关，并用于同一连接稍后的 Identify 或 Resume。
                        #region 步骤 1：换取访问令牌
                        token = await Api.ExchangeTokenAsync(startup.Token).ConfigureAwait(false);
                        #endregion

                        // 只访问客户端选择的普通或分片接入点，不使用固定的网关地址。
                        #region 步骤 2：查询 WSS 接入地址
                        var endpoint = await Api.QueryGatewayAsync(token.access_token, startup.Token).ConfigureAwait(false);
                        #endregion

                        // 拿到地址不等于已连接；只有打开的套接字才能交给接收循环。
                        #region 步骤 3：完成 WebSocket 握手
                        socket = await HandshakeAsync(endpoint, startup.Token).ConfigureAwait(false);
                        #endregion
                    }
                    catch (OperationCanceledException) when (!run.Lifetime.IsCancellationRequested && startup.IsCancellationRequested)
                    {
                        throw new BotGatewayException($"启动超时：未能在 {timeout.TotalSeconds:g} 秒内完成网关连接。");
                    }
                }

                // 从此后台独立处理报文；启动方不必等待网关发送 Hello 或完成鉴权。
                #region 步骤 4：安排后台接收，完成启动
                var receive = StartReceiving(socket, token, previous?.intents ?? mask, previous?.shard ?? shard!,
                    previous, run.Lifetime.Token, HandleGatewayPayload);
                token = null; // 令牌已交给会话，不在等待接收结束期间额外持有。
                run.StartupCompleted.SetResult(true);
                #endregion

                await receive.ConfigureAwait(false);
            }
            catch (Exception ex) { error = ex; }
            finally { await FinishSessionAsync(run, socket, error).ConfigureAwait(false); }
        }

        // 每条已重组、已解析的网关报文都会到这里；不符合当前阶段的报文不触发发送。
        Task HandleGatewayPayload(GatewaySession session, string text, JsonObject payload, GatewayDispatchEventArgs? message)
        {
            // 只采纳本连接的首个 Hello，从中读取网关给出的原始心跳间隔。
            #region 步骤 5：识别 Hello，读取网关心跳间隔
            bool shouldAuthenticate = session.TryReadHello(payload);
            #endregion

            // 成功写入后才通知订阅者；这一条 Hello 不再参与 READY 判断。
            #region 步骤 6：首次 Hello 后发送 Identify 或 Resume
            if (shouldAuthenticate) return session.SendAuthenticationAsync();
            #endregion

            // Reconnect 保留检查点；Invalid Session 废弃检查点。由调用方选择何时再次连接。
            if (session.EndOnGatewaySignal(payload)) return Task.CompletedTask;

            bool established = false;
            if (resume && session.ConfirmResumed(payload))
            {
                established = true;
            }
            else if (message is not null)
            {
                // 某些类型的通知要求正文；被过滤的坏消息不单独推进恢复位置。
                if (message is GatewayTextMessageEventArgs chat && string.IsNullOrWhiteSpace(chat.Content))
                    return Task.CompletedTask;
                Events.PublishDispatch(this, message);
            }
            else
            {
                #region 步骤 7：确认 READY，计算本连接的心跳周期
                var ready = session.ConfirmFirstReady(text, payload, out var interval);
                #endregion
                if (ready is not null)
                {
                    #region 步骤 8：启动唯一的心跳任务，再通知应用鉴权成功
                    session.StartHeartbeat(interval);
                    Events.PublishReady(this, ready);
                    established = true;
                    #endregion
                }
                else if (!GatewaySession.IsUnmodeledDispatch(payload)) return Task.CompletedTask;
            }

            // 正常派发、原文交付和重放都在同一接收循环串行完成。提交后才把本次鉴权确认交给调用者。
            session.CommitDispatchSequence(payload);
            if (established) run.Established.TrySetResult(true);
            return Task.CompletedTask;
        }
    }

    /// <summary>安排后台接收并管理本连接专用的协议状态；同步到达的报文或用户回调不会阻塞启动线程。</summary>
    /// <param name="socket">已握手的连接，接收结束后由外层托管会话释放。</param>
    /// <param name="token">仅供本次 Identify 或 Resume 使用的访问令牌。</param>
    /// <param name="intents">本次启动已固定的订阅掩码。</param>
    /// <param name="shard">本次启动独有的分片副本。</param>
    /// <param name="previous">恢复时使用的会话检查点；全新 Identify 时为 null。</param>
    /// <param name="cancellationToken">本次会话的取消信号，而非启动超时信号。</param>
    /// <param name="onPayload">完整下行 JSON 报文的处理函数；接收循环会等待它完成。</param>
    /// <returns>后台接收及协议状态清理结束时完成的任务。</returns>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    private Task StartReceiving(WebSocket socket, AppAccessToken token, uint intents, int[] shard, ResumeCheckpoint? previous,
        CancellationToken cancellationToken, Func<GatewaySession, string, JsonObject, GatewayDispatchEventArgs?, Task> onPayload)
    {
        var session = new GatewaySession(this, socket, token, intents, shard, previous, onPayload);
        try
        {
            return Task.Run(async () =>
            {
                using (session)
                    await ReceiveLoopAsync(socket, cancellationToken, session).ConfigureAwait(false);
            });
        }
        catch
        {
            session.Dispose(); // 未能入队时，接收任务没有接管会话。
            throw;
        }
    }

    /// <summary>
    /// 最近一次被接受的 StartBot 或 ResumeBot 的最终结果。首次启动前是已完成的空任务。
    /// 正常关闭时成功，主动取消时取消，启动、接收、鉴权或心跳发送失败或订阅被拒绝时报告异常；
    /// 任务结束前已对本次启动接管的连接执行清理；清理失败也可能使任务异常结束。
    /// 低级连接和监听方法不改变此属性。
    /// </summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public Task Completion
    {
        get { lock (lifecycleGate) return completion; }
    }

    /// <summary>
    /// 只停止调用时正在启动或运行的托管会话。不退订、不释放客户端；停止后可再次启动。
    /// 空闲、重复停止或已释放时也可安全调用。不接管调用者通过低层方法建立或监听的连接。
    /// 同步通知处理器可以请求停止，但请勿在处理器中阻塞等待自身退出。
    /// </summary>
    /// <returns>本次收发与资源清理完毕且 <see cref="Completion"/> 已结算后成功完成；取消或原始故障仍由启动任务或 Completion 表达。</returns>
    public Task StopAsync()
    {
        lock (lifecycleGate) return RequestStopLocked();
    }

    /// <summary>
    /// 终结本实例，隐式停止托管启动或连接，等到资源清理结束。重复释放安全；释放开始后不能再次启动。
    /// 不释放注入的 HTTP 客户端或调用者独立取得的套接字，不中止低层监听。
    /// 运行结果仍由 <see cref="Completion"/> 报告，请勿在同步通知处理器中阻塞等待释放。
    /// </summary>
    /// <returns>当前托管启动或会话结束并清理完成时成功结束的任务。</returns>
    public ValueTask DisposeAsync()
    {
        lock (lifecycleGate)
        {
            if (disposal is null)
            {
                Interlocked.CompareExchange(ref instance, null, this);
                checkpoint = null;
                disposal = RequestStopLocked();
            }
            return new ValueTask(disposal);
        }
    }

    #region 托管启动与清理的内部实现

    /// <summary>一次已接受的托管启动，持有本次取消源、协议结果和不传播协议异常的清理结果。</summary>
    private sealed class ManagedRun
    {
        internal readonly CancellationTokenSource Lifetime = new();
        internal readonly TaskCompletionSource<bool> Established = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource<bool> StartupCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource<bool> SessionCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource<bool> CleanupCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        // 这两个字段仅在 lifecycleGate 内访问；回调和取消源的释放都在锁外。
        internal Task? CancelDispatch;
        internal bool Finishing;
    }

    /// <summary>取得并校验本次 <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">Identify</see> 使用的分片副本，不持有调用者的可变数组。</summary>
    /// <param name="shard">调用者选择的 [分片编号, 总片数]；null 表示不分片。</param>
    /// <returns>本次会话专用的两元素数组。</returns>
    /// <exception cref="ArgumentException">长度、分片编号或总片数无效。</exception>
    private static int[] SnapshotShard(int[]? shard)
    {
        if (shard is null) return [0, 1];
        if (shard.Length != 2)
            throw new ArgumentException("分片参数必须包含编号和总片数两个整数。", nameof(shard));
        int[] snapshot = (int[])shard.Clone();
        if (snapshot[1] <= 0 || snapshot[0] < 0 || snapshot[0] >= snapshot[1])
            throw new ArgumentException("总片数必须大于零，编号必须从零开始且小于总片数。", nameof(shard));
        return snapshot;
    }

    /// <summary>释放这次连接，等待取消回调退出，最后归还接收位置并公布会话与清理结果。</summary>
    /// <param name="run">本次已结束收发或启动失败的托管会话。</param>
    /// <param name="socket">本次托管启动接管的套接字；握手未成功时为 null。</param>
    /// <param name="error">启动或收发失败的异常；正常关闭时为 null。</param>
    /// <returns>完成本次收尾后结束；已停止接收新的取消请求，不会与取消源的释放竞态。</returns>
    private async Task FinishSessionAsync(ManagedRun run, WebSocket? socket, Exception? error)
    {
        try { socket?.Dispose(); }
        catch (Exception) { error ??= new BotGatewayException("释放网关连接失败。"); }

        Task? dispatch;
        lock (lifecycleGate)
        {
            run.Finishing = true;
            dispatch = run.CancelDispatch;
        }
        if (dispatch is not null) await dispatch.ConfigureAwait(false);
        run.Lifetime.Dispose();

        lock (lifecycleGate)
        {
            activeRun = null;
            receiverReserved = false;
            if (!run.Established.Task.IsCompleted)
                SetOutcome(run.Established, error ?? new BotGatewayException("网关连接在会话鉴权确认前已结束。"));
            SetOutcome(run.SessionCompleted, error);
            if (!run.StartupCompleted.Task.IsCompleted) SetOutcome(run.StartupCompleted, error);
            // await StopAsync 返回时，调用方先前拿到的两个公开任务一定均已结算。
            run.CleanupCompleted.SetResult(true);
        }
    }

    /// <summary>将实际结果发布给本次启动或会话，不因停止或释放而替换已经发生的故障。</summary>
    /// <param name="target">本次启动或会话独有的完成源，续行始终异步运行。</param>
    /// <param name="error">原始故障或取消异常；正常结束为 null。</param>
    private static void SetOutcome(TaskCompletionSource<bool> target, Exception? error)
    {
        if (error is OperationCanceledException canceled)
            target.TrySetCanceled(canceled.CancellationToken);
        else if (error is not null)
        {
            target.SetException(error);
            // 即使调用方只等待清理也观察到后台故障；await 对应的公开任务仍会抛出原错误。
            _ = target.Task.Exception;
        }
        else target.SetResult(true);
    }

    /// <summary>在生命周期锁内阻止正在释放或已释放的客户端接收新操作。</summary>
    /// <exception cref="ObjectDisposedException">释放流程已经开始。</exception>
    internal void ThrowIfDisposed()
    {
        lock (lifecycleGate)
        {
            if (disposal is not null) throw new ObjectDisposedException(nameof(BotClient));
        }
    }

    /// <summary>在生命周期锁内占用客户端唯一的接收位置，先于任何联网操作。</summary>
    /// <exception cref="InvalidOperationException">另一操作已占用接收位置。</exception>
    /// <exception cref="ObjectDisposedException">释放流程已经开始。</exception>
    private void ReserveReceiver()
    {
        ThrowIfDisposed();
        if (receiverReserved) throw new InvalidOperationException("客户端已有活动的启动或网关接收操作。");
        receiverReserved = true;
    }

    /// <summary>在生命周期锁内选定本次托管启动、合并并发停止；仅在工作线程上实际触发取消。</summary>
    /// <returns>该会话独有的清理任务；无托管启动时立即完成。</returns>
    private Task RequestStopLocked()
    {
        var run = activeRun;
        if (run is null) return Task.CompletedTask;
        if (!run.Finishing)
            run.CancelDispatch ??= Task.Run(() =>
            {
                try { run.Lifetime.Cancel(); }
                catch (AggregateException) { /* 第三方传输的取消回调异常不替换会话结果。 */ }
            });
        return run.CleanupCompleted.Task;
    }

    #endregion
}
