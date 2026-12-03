using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace QQBot.Official.Net.Tests;

// All transports are local fakes. No real credentials, HTTP requests or sockets.
/// <summary>在内存中模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>和套接字连接；只记录测试请求，不使用真实凭据或网络。</summary>
internal sealed class GatewayFixture : HttpMessageHandler
{
    public const string AppId = "fixture-app-id";
    public const string Secret = "fixture-secret-never-log";
    public const string Token = "fixture-token-never-log";
    public const string GatewayUrl = "wss://discovered.example.invalid/from-discovery";
    public const string TokenUrl = "https://api.bot.qq.com/app/getAppAccessToken";
    public const string DiscoveryUrl = "https://api.bot.qq.com/gateway";
    public const string ShardedDiscoveryUrl = "https://api.bot.qq.com/gateway/bot";
    public const string BotInfoUrl = "https://api.bot.qq.com/users/@me";

    public HttpStatusCode TokenStatus { get; set; } = HttpStatusCode.OK;
    public string TokenResponse { get; set; } = JsonSerializer.Serialize(new { access_token = Token, expires_in = "123" });
    public HttpStatusCode GatewayStatus { get; set; } = HttpStatusCode.OK;
    /// <summary>可选的传输控制点：请求已进入假服务器、尚未响应时，可按 URL 暂挂并观察取消。</summary>
    public Func<string, CancellationToken, Task>? BeforeHttpResponse { get; set; }
    /// <summary>可选的业务查询响应器。未安装时仍拒绝所有未登记的目标，不接触外网。</summary>
    public Func<HttpRequestMessage, HttpResponseMessage>? HandleQuery { get; set; }
    public string GatewayResponse { get; set; } = JsonSerializer.Serialize(new { url = GatewayUrl });
    public HttpStatusCode BotInfoStatus { get; set; } = HttpStatusCode.OK;
    public string BotInfoResponse { get; set; } = """{"id":"bot-offline","username":"离线机器人","bot":true}""";
    public List<string> Calls { get; } = [];
    public FakeSocket Socket { get; set; } = new(WebSocketState.Open);
    public Exception? ConnectFailure { get; set; }
    public string? CredentialsJson { get; private set; }
    public string? TokenAuthorization { get; private set; }
    public string? GatewayAuthorization { get; private set; }
    public bool GatewayHasBody { get; private set; }
    public string? BotInfoAuthorization { get; private set; }
    public bool BotInfoHasBody { get; private set; }

    /// <summary>按地址记录模拟请求，并返回预设的令牌、<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">机器人详情</see>或通用／<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片接入点</see>响应。</summary>
    /// <param name="request">SDK 发给模拟传输的 HTTP 请求。</param>
    /// <param name="cancellationToken">在记录请求前检查的取消标记。</param>
    /// <returns>具有当前场景预设状态码和 JSON 正文的本地响应。</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var url = request.RequestUri!.AbsoluteUri;
        Calls.Add($"{request.Method} {url}");
        if (BeforeHttpResponse is { } before) await before(url, cancellationToken);
        if (url == TokenUrl)
        {
            TokenAuthorization = request.Headers.Authorization?.ToString();
            CredentialsJson = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return Response(TokenStatus, TokenResponse);
        }
        if (url == BotInfoUrl)
        {
            BotInfoAuthorization = request.Headers.Authorization?.ToString();
            BotInfoHasBody = request.Content is not null;
            return Response(BotInfoStatus, BotInfoResponse);
        }
        if (url != DiscoveryUrl && url != ShardedDiscoveryUrl)
            return HandleQuery?.Invoke(request) ?? throw new InvalidOperationException("Unexpected HTTP destination.");
        GatewayAuthorization = request.Headers.Authorization?.ToString();
        GatewayHasBody = request.Content is not null;
        return Response(GatewayStatus, GatewayResponse);
    }

    /// <summary>记录传入的<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>地址，返回预设套接字或模拟握手异常，不建立网络连接。</summary>
    /// <param name="uri">SDK 从模拟响应中解析出的 WSS 地址。</param>
    /// <param name="cancellationToken">由 SDK 传入；模拟器允许在取消后仍返回套接字以测试竞态。</param>
    /// <returns>携带预设套接字或预设异常的任务。</returns>
    public Task<WebSocket> Connect(Uri uri, CancellationToken cancellationToken)
    {
        Calls.Add($"CONNECT {uri.AbsoluteUri}");
        return ConnectFailure is null ? Task.FromResult<WebSocket>(Socket) : Task.FromException<WebSocket>(ConnectFailure);
    }

    /// <summary>创建供模拟 HTTP 传输使用的 UTF-8 JSON 响应。</summary>
    /// <param name="status">要返回的 HTTP 状态码。</param>
    /// <param name="body">测试提供的原始响应正文，可故意不是有效 JSON。</param>
    /// <returns>包含指定状态和正文的 HTTP 响应。</returns>
    private static HttpResponseMessage Response(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}

/// <summary>按测试指定顺序模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的文本分片、发送和关闭，不打开网络套接字。</summary>
/// <param name="state">模拟连接的初始 WebSocket 状态。</param>
internal sealed class FakeSocket(WebSocketState state) : WebSocket
{
    // Each frame is smaller than the SDK's read buffer. No socket I/O, sleeps or external services.
    private readonly Queue<(byte[] Payload, WebSocketMessageType Type, bool Last)> frames = new();
    private WebSocketCloseStatus? closeStatus;
    private WebSocketCloseStatus? queuedCloseStatus;
    private string? queuedCloseReason;
    private string? closeReason;
    private int reads;
    private int writers;
    private int overlappingWrites;
    public const string RawText = """{ "op":10, "d":{"test":"原始🚀报文"} }""";
    public Exception? ReadFailure { get; set; }
    public bool WaitForCancellationWhenEmpty { get; set; }
    public TaskCompletionSource<bool> WaitingForFrame { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Func<int, CancellationToken, Task>? BeforeRead { get; set; }
    public Func<CancellationToken, Task>? BeforeSend { get; set; }
    public Action<Task>? OnSendTaskCreated { get; set; }
    public Func<CancellationToken, Task>? BeforeClose { get; set; }
    public bool OverlappingWrites => Volatile.Read(ref overlappingWrites) != 0;
    public List<(WebSocketMessageType Type, bool Last, string Text)> SentFrames { get; } = [];
    public int ApplicationSends { get; private set; }
    public int CloseReplies { get; private set; }
    public bool Disposed { get; private set; }
    public override WebSocketState State => Disposed ? WebSocketState.Closed : state;
    public override WebSocketCloseStatus? CloseStatus => closeStatus;
    public override string? CloseStatusDescription => closeReason;
    public override string? SubProtocol => null;
    /// <summary>将一段原始 UTF-8 字节排入模拟下行文本队列，允许从多字节字符中间分片。</summary>
    /// <param name="payload">当前片段的原始字节。</param>
    /// <param name="last">是否在这个片段结束整条 WebSocket 消息。</param>
    public void EnqueueText(byte[] payload, bool last) => frames.Enqueue((payload, WebSocketMessageType.Text, last));
    /// <summary>将对端的关闭帧排在已有分片之后，供接收循环读取。</summary>
    /// <param name="status">模拟关闭帧携带的状态码。</param>
    /// <param name="reason">对端说明；默认放入合成的秘密，防止诊断误传敏感文本。</param>
    public void EnqueueClose(WebSocketCloseStatus? status = WebSocketCloseStatus.NormalClosure, string? reason = GatewayFixture.Secret)
    {
        queuedCloseStatus = status;
        queuedCloseReason = reason;
        frames.Enqueue(([], WebSocketMessageType.Close, true));
    }
    /// <summary>将一条模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的 Hello 文本从首个中文字符的 UTF-8 字节中间拆成两段入队。</summary>
    public void EnqueueFragmentedMessage()
    {
        var bytes = Encoding.UTF8.GetBytes(RawText);
        // Split in the middle of the first Chinese character.
        var split = Array.FindIndex(bytes, b => b >= 0x80) + 1;
        EnqueueText(bytes.Take(split).ToArray(), false);
        EnqueueText(bytes.Skip(split).ToArray(), true);
    }
    /// <summary>标记传输被中止，与所有者稍后显式释放套接字分开记录。挂起读写由各自收到的取消信号唤醒。</summary>
    public override void Abort() => state = WebSocketState.Aborted;
    /// <summary>标记模拟套接字已释放，使状态查询返回已关闭。</summary>
    public override void Dispose() => Disposed = true;
    /// <summary>复用模拟关闭应答的路径，不等待对端确认。</summary>
    /// <param name="closeStatus">本地关闭状态码；模拟器不向实际网关转发。</param>
    /// <param name="statusDescription">关闭说明；模拟器不记录或转发此文本。</param>
    /// <param name="cancellationToken">可取消测试注入的关闭等待。</param>
    /// <returns>测试关闭门闩放行且本地关闭应答状态已更新的任务。</returns>
    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        => CloseOutputAsync(closeStatus, statusDescription, cancellationToken);
    /// <summary>增加关闭应答计数并把模拟连接状态置为已关闭。</summary>
    /// <param name="closeStatus">本地关闭状态码；模拟器不向实际网关转发。</param>
    /// <param name="statusDescription">关闭说明；模拟器不记录或转发此文本。</param>
    /// <param name="cancellationToken">可取消测试注入的关闭等待。</param>
    /// <returns>测试关闭门闩放行并完成本地状态更新的任务。</returns>
    public override async Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        BeginWrite();
        try
        {
            if (BeforeClose is not null) await BeforeClose(cancellationToken);
            CloseReplies++;
            state = WebSocketState.Closed;
        }
        finally { Interlocked.Decrement(ref writers); }
    }
    /// <summary>依序取出一个预置分片或关闭帧；队列为空时按测试设置报告故障或等待取消。</summary>
    /// <param name="buffer">接收本次模拟文本分片字节的目标缓冲区。</param>
    /// <param name="cancellationToken">取消挂起的接收及测试控制点的等待。</param>
    /// <returns>描述字节数、分片边界或模拟对端关闭信息的接收结果。</returns>
    public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (BeforeRead is not null) await BeforeRead(++reads, cancellationToken);
        if (frames.Count == 0)
        {
            if (ReadFailure is not null) throw ReadFailure;
            if (!WaitForCancellationWhenEmpty) throw new InvalidOperationException("Unexpected extra ReceiveAsync.");
            WaitingForFrame.TrySetResult(true);
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("Expected test cancellation.");
        }
        var frame = frames.Dequeue();
        if (frame.Type == WebSocketMessageType.Close)
        {
            state = WebSocketState.CloseReceived;
            closeStatus = queuedCloseStatus;
            closeReason = queuedCloseReason;
            return new(0, frame.Type, true, closeStatus, CloseStatusDescription);
        }
        Array.Copy(frame.Payload, 0, buffer.Array!, buffer.Offset, frame.Payload.Length);
        return new(frame.Payload.Length, frame.Type, frame.Last);
    }
    /// <summary>记录模拟发送尝试；通过控制点且未取消时，才把严格 UTF-8 解码的帧记为成功。</summary>
    /// <param name="buffer">待写入的模拟出站帧字节。</param>
    /// <param name="messageType">客户端指定的帧类型。</param>
    /// <param name="endOfMessage">该片段是否终结本条消息。</param>
    /// <param name="cancellationToken">用于中止模拟发送或控制点等待的取消标记。</param>
    /// <returns>控制点放行并记录成功帧后完成的任务。</returns>
    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        var send = WriteFrameAsync(buffer, messageType, endOfMessage, cancellationToken);
        // 同步交出实际返回的任务，以便测试在任务已经故障、SDK 尚未处理异常时取消。
        OnSendTaskCreated?.Invoke(send);
        return send;
    }

    /// <summary>在模拟套接字上执行一次可阻塞或失败的完整写入，不包装已经产生的写任务。</summary>
    /// <param name="buffer">本帧的原始字节。</param>
    /// <param name="messageType">SDK 指定的消息类型。</param>
    /// <param name="endOfMessage">此帧是否终结消息。</param>
    /// <param name="cancellationToken">取消当前写操作和门闩等待。</param>
    /// <returns>包含该次写的真实失败或完成状态的任务。</returns>
    private async Task WriteFrameAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
        CancellationToken cancellationToken)
    {
        BeginWrite();
        try
        {
            ApplicationSends++;
            if (BeforeSend is not null) await BeforeSend(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            SentFrames.Add((messageType, endOfMessage, new UTF8Encoding(false, true).GetString(buffer.Array!, buffer.Offset, buffer.Count)));
        }
        finally { Interlocked.Decrement(ref writers); }
    }

    /// <summary>将控制帧和应用写算作同一种套接字写操作，保留任何重叠记录供收尾后断言。</summary>
    private void BeginWrite()
    {
        if (Interlocked.Increment(ref writers) != 1) Interlocked.Exchange(ref overlappingWrites, 1);
    }
}
