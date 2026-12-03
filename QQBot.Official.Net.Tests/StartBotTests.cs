using System.Net;
using System.Net.WebSockets;
using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>使用模拟 HTTP 和套接字验证一步启动及会话生命周期，不实际连接<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</summary>
public class StartBotTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private static readonly string[] StartupCalls = [$"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}"];

    /// <summary>在托管启动的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">令牌交换</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">网关发现</see>请求尚未响应时停止；内部取消必须到达 HTTP 传输，不得继续后续步骤。</summary>
    /// <param name="pendingUrl">需暂停响应的假 HTTP 端点。</param>
    /// <param name="expectedCalls">停止时已进入 HTTP 传输的请求数。</param>
    /// <returns>在停止返回、启动和会话均报告取消且没有握手或断开通知后完成。</returns>
    [Theory]
    [InlineData(TokenUrl, 1)]
    [InlineData(DiscoveryUrl, 2)]
    public async Task StopWhileWaitingForStartupHttpCancelsTransportAndDoesNotHandshake(string pendingUrl, int expectedCalls)
    {
        var gate = new TestGate();
        CancellationToken httpToken = default;
        var fake = new GatewayFixture
        {
            BeforeHttpResponse = (url, ct) =>
            {
                if (url != pendingUrl) return Task.CompletedTask;
                httpToken = ct;
                return gate.Wait(ct);
            }
        };
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        int disconnects = 0;
        bot.Events.DisconnectionHappened += (_, _) => disconnects++;

        var starting = bot.StartBot();
        var completion = bot.Completion;
        try
        {
            await gate.Entered.WaitAsync(Limit);
            await bot.StopAsync().WaitAsync(Limit); // 门闩仍关闭，只能由本次启动的取消信号让传输结束。
            Assert.True(httpToken.IsCancellationRequested);
            Assert.True(starting.IsCanceled);
            Assert.True(completion.IsCanceled);
        }
        finally { gate.Open(); }

        Assert.Equal(StartupCalls.Take(expectedCalls), fake.Calls);
        Assert.Equal(0, disconnects);
    }

    /// <summary>用<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">分片 Hello、Identify 与关闭</see>核对两种接口收到同一份通知；一个出站观察者抛错不妨碍其他人收到它。</summary>
    /// <returns>在模拟连接释放且收发次数核对完成时结束的测试任务。</returns>
    [Fact]
    public async Task StartBotAloneDeliversTheFirstRawMessageAndOneDisconnectToBothInterfaces()
    {
        var fake = new GatewayFixture();
        fake.Socket.EnqueueFragmentedMessage();
        fake.Socket.EnqueueClose();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        Assert.Same(bot.RawMessageReceived, bot.Events.ReceivedStream);
        Assert.Same(bot.RawMessageSent, bot.Events.SentStream);
        Assert.Same(bot.DisconnectionHappened, bot.Events.DisconnectedStream);
        foreach (var name in new[] { nameof(GatewayEvents.ReceivedStream), nameof(GatewayEvents.SentStream), nameof(GatewayEvents.DisconnectedStream) })
            Assert.NotNull(typeof(GatewayEvents).GetProperty(name)?.GetGetMethod());
        var events = new List<EventArgs>();
        var stream = new List<EventArgs>();
        int attempts = 0;
        using var failing = bot.RawMessageSent.Subscribe(_ =>
        {
            attempts++;
            throw new InvalidOperationException("Test observer failed.");
        });
        bot.Events.RawMessageReceived += (_, e) => events.Add(e);
        bot.Events.RawMessageSent += (_, e) => events.Add(e);
        bot.Events.DisconnectionHappened += (_, e) => events.Add(e);
        using var raw = bot.Events.ReceivedStream.Subscribe(stream.Add);
        using var sent = bot.Events.SentStream.Subscribe(stream.Add);
        using var end = bot.Events.DisconnectedStream.Subscribe(stream.Add);

        await bot.StartBot().WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);

        Assert.Equal(StartupCalls, fake.Calls);
        Assert.Equal(1, attempts);
        Assert.Collection(events,
            e => Assert.Equal(FakeSocket.RawText, Assert.IsType<RawMessageEventArgs>(e).Text),
            e => Assert.IsType<RawMessageSentEventArgs>(e),
            e => Assert.Equal(WebSocketCloseStatus.NormalClosure, Assert.IsType<DisconnectionEventArgs>(e).CloseStatus));
        Assert.Equal(events.Count, stream.Count);
        for (int i = 0; i < events.Count; i++) Assert.Same(events[i], stream[i]);
        Assert.True(fake.Socket.Disposed);
        Assert.Equal(1, fake.Socket.ApplicationSends); // A complete Hello now triggers Identify on the managed path.
    }

    /// <summary>验证启动不等候接收结束，无论取消还是释放客户端，都能终止会话并释放其套接字。</summary>
    /// <param name="stopByDispose">为 true 时终态释放；否则停止当前会话。</param>
    /// <returns>在检查取消、重复释放及释放后的启动行为时完成的测试任务。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartReturnsWhileReceivingAndBothStopPathsReleaseTheOwnedSocket(bool stopByDispose)
    {
        var fake = new GatewayFixture();
        fake.Socket.WaitForCancellationWhenEmpty = true;
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        int disconnects = 0;
        using var end = bot.DisconnectionHappened.Subscribe(_ => disconnects++);

        await bot.StartBot().WaitAsync(Limit);
        var listening = bot.Completion;
        await fake.Socket.WaitingForFrame.Task.WaitAsync(Limit);
        Assert.False(listening.IsCompleted);
        Assert.False(fake.Socket.Disposed);
        await Assert.ThrowsAsync<InvalidOperationException>(() => bot.StartBot().WaitAsync(Limit));
        Assert.Equal(StartupCalls, fake.Calls);
        Assert.Equal(0, disconnects);

        if (stopByDispose) await bot.DisposeAsync().AsTask().WaitAsync(Limit);
        else await bot.StopAsync().WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listening.WaitAsync(Limit));
        Assert.True(listening.IsCanceled);
        Assert.True(fake.Socket.Disposed);
        Assert.Equal(1, disconnects);

        await bot.DisposeAsync().AsTask().WaitAsync(Limit);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => bot.StartBot().WaitAsync(Limit));
        Assert.Equal(StartupCalls, fake.Calls);
        Assert.Equal(1, disconnects);
    }

    /// <summary>显式参数校验同步抛出；释放后，无参启动返回失败任务，而显式重载在返回任务前就报告释放。</summary>
    /// <returns>验证拒绝不会联网或替换已有会话结果后完成。</returns>
    [Fact]
    public async Task StartOverloadsKeepSynchronousAndTaskFailuresDistinct()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var completion = bot.Completion;
        Assert.Throws<ArgumentNullException>(() => { _ = bot.StartBot(null!); });
        Assert.Same(completion, bot.Completion);

        await bot.DisposeAsync();
        Task rejected = bot.StartBot();
        Assert.True(rejected.IsFaulted);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => rejected);
        Assert.Throws<ObjectDisposedException>(() => { _ = bot.StartBot(Array.Empty<Intent>()); });
        Assert.Same(completion, bot.Completion);
        Assert.Empty(fake.Calls);
    }

    /// <summary>暂停模拟握手后发起第二次启动，确认它立即失败而不重复请求或握手。</summary>
    /// <returns>在恢复初次握手并核对请求次数后完成的测试任务。</returns>
    [Fact]
    public async Task DuplicateStartupDuringHandshakeDoesNotIssueAnotherHttpOrWebSocketRequest()
    {
        var fake = new GatewayFixture();
        fake.Socket.EnqueueClose();
        var inHandshake = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueHandshake = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        int handshakes = 0;
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, async (uri, ct) =>
        {
            Interlocked.Increment(ref handshakes);
            inHandshake.TrySetResult(true);
            await continueHandshake.Task.WaitAsync(ct);
            return await fake.Connect(uri, ct);
        });

        var starting = bot.StartBot();
        await inHandshake.Task.WaitAsync(Limit);
        try
        {
            Assert.False(starting.IsCompleted);
            Task defaultRejected = bot.StartBot();
            Task explicitRejected = bot.StartBot(Array.Empty<Intent>());
            Assert.True(defaultRejected.IsFaulted && explicitRejected.IsFaulted);
            await Assert.ThrowsAsync<InvalidOperationException>(() => defaultRejected);
            await Assert.ThrowsAsync<InvalidOperationException>(() => explicitRejected);
            Assert.Equal([$"POST {TokenUrl}", $"GET {DiscoveryUrl}"], fake.Calls);
            Assert.Equal(1, handshakes);
        }
        finally { continueHandshake.TrySetResult(true); }
        await starting.WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);
        Assert.Equal(StartupCalls, fake.Calls);
    }

    /// <summary>在<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>或握手处注入失败，核对异常类型、允许公开的诊断以及未建立连接时的零通知。</summary>
    /// <param name="stage">注入失败的启动环节。</param>
    /// <param name="calls">失败前预期记录的模拟传输调用次数。</param>
    /// <param name="errorType">启动和会话任务均应报告的异常类型。</param>
    /// <param name="diagnostic">预期包含的非敏感诊断片段。</param>
    /// <returns>在检查两个任务的异常、请求记录和通知后完成的测试任务。</returns>
    [Theory]
    [InlineData("tokenHttp", 1, typeof(BotAuthenticationException), "401")]
    [InlineData("tokenBusiness", 1, typeof(BotAuthenticationException), "拒绝")]
    [InlineData("gatewayHttp", 2, typeof(BotGatewayException), "403")]
    [InlineData("gatewayBusiness", 2, typeof(BotGatewayException), "拒绝")]
    [InlineData("handshake", 3, typeof(BotGatewayException), "握手")]
    [InlineData("notOpen", 3, typeof(BotGatewayException), "握手")]
    public async Task FailedStartupReportsSanitizedErrorAndNeitherInterfacePublishesNotifications(
        string stage, int calls, Type errorType, string diagnostic)
    {
        var fake = stage switch
        {
            "tokenHttp" => new GatewayFixture { TokenStatus = HttpStatusCode.Unauthorized, TokenResponse = Secret },
            "tokenBusiness" => new GatewayFixture
                { TokenResponse = JsonSerializer.Serialize(new { code = 42, message = Secret, access_token = Token, expires_in = 123 }) },
            "gatewayHttp" => new GatewayFixture { GatewayStatus = HttpStatusCode.Forbidden, GatewayResponse = Secret },
            "gatewayBusiness" => new GatewayFixture
                { GatewayResponse = JsonSerializer.Serialize(new { err_code = 1, message = Secret, url = GatewayUrl }) },
            "handshake" => new GatewayFixture { ConnectFailure = new WebSocketException($"{Token}: {Secret}") },
            _ => new GatewayFixture { Socket = new FakeSocket(WebSocketState.Connecting) }
        };
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var notifications = new List<string>();
        bot.Events.RawMessageReceived += (_, _) => notifications.Add("event:raw");
        bot.Events.RawMessageSent += (_, _) => notifications.Add("event:sent");
        bot.Events.DisconnectionHappened += (_, _) => notifications.Add("event:end");
        using var raw = bot.RawMessageReceived.Subscribe(_ => notifications.Add("observable:raw"));
        using var sent = bot.RawMessageSent.Subscribe(_ => notifications.Add("observable:sent"));
        using var end = bot.DisconnectionHappened.Subscribe(_ => notifications.Add("observable:end"));

        var startupError = await Assert.ThrowsAsync(errorType, () => bot.StartBot().WaitAsync(Limit));
        var completionError = await Assert.ThrowsAsync(errorType, () => bot.Completion.WaitAsync(Limit));
        foreach (var error in new[] { startupError, completionError })
        {
            Assert.Contains(diagnostic, error.Message);
            Assert.DoesNotContain(AppId, error.ToString());
            Assert.DoesNotContain(Secret, error.ToString());
            Assert.DoesNotContain(Token, error.ToString());
        }
        Assert.Equal(StartupCalls.Take(calls), fake.Calls);
        Assert.Empty(notifications);
        if (stage == "notOpen") Assert.True(fake.Socket.Disposed);
    }

    /// <summary>确认握手失败后由调用者再次启动能复用原订阅，第二次会话的报文和断开不会重复。</summary>
    /// <returns>在检查首次失败和第二次成功结束的会话后完成的测试任务。</returns>
    [Fact]
    public async Task RetryAfterFailedHandshakeKeepsExistingSubscriptionsAndPublishesOnce()
    {
        var fake = new GatewayFixture();
        fake.Socket.EnqueueFragmentedMessage();
        fake.Socket.EnqueueClose();
        int attempts = 0;
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, (uri, ct) =>
            ++attempts == 1 ? Task.FromException<WebSocket>(new WebSocketException()) : fake.Connect(uri, ct));
        var events = new List<string>();
        var stream = new List<string>();
        bot.Events.RawMessageReceived += (_, e) => events.Add(e.Text);
        bot.Events.DisconnectionHappened += (_, e) => events.Add("close:" + e.CloseStatus);
        using var raw = bot.RawMessageReceived.Subscribe(e => stream.Add(e.Text));
        using var end = bot.DisconnectionHappened.Subscribe(e => stream.Add("close:" + e.CloseStatus));

        await Assert.ThrowsAsync<BotGatewayException>(() => bot.StartBot().WaitAsync(Limit));
        var failedSession = bot.Completion;
        await Assert.ThrowsAsync<BotGatewayException>(() => failedSession.WaitAsync(Limit));
        Assert.Empty(events);
        Assert.Empty(stream);

        await bot.StartBot().WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);
        Assert.True(failedSession.IsFaulted);
        Assert.Equal(2, attempts);
        Assert.Equal([FakeSocket.RawText, "close:NormalClosure"], events);
        Assert.Equal(events, stream);
        Assert.True(fake.Socket.Disposed);
    }

    /// <summary>模拟握手期间取消后连接器才返回套接字，确保 SDK 释放迟到的连接且不报告虚假断开。</summary>
    /// <returns>在核对启动和会话均被取消、连接已释放后完成的测试任务。</returns>
    [Fact]
    public async Task CancellingDuringHandshakeDisposesALateSocketWithoutAFictitiousDisconnect()
    {
        var fake = new GatewayFixture();
        var inHandshake = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(fake);
        var stopReachedConnector = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var bot = new BotClient(AppId, Secret, http, async (uri, ct) =>
        {
            // Simulate a connector returning a still-open socket just after the token was cancelled.
            using var registration = ct.Register(() => stopReachedConnector.TrySetResult(true));
            inHandshake.TrySetResult(true);
            await release.Task.WaitAsync(Limit);
            return await fake.Connect(uri, ct);
        });
        int disconnects = 0;
        bot.Events.DisconnectionHappened += (_, _) => disconnects++;
        var startup = bot.StartBot();
        var originalCompletion = bot.Completion;
        Task stop = Task.CompletedTask;
        try
        {
            await inHandshake.Task.WaitAsync(Limit);
            stop = bot.StopAsync();
            await stopReachedConnector.Task.WaitAsync(Limit);
            Assert.False(stop.IsCompleted);
            Assert.False(originalCompletion.IsCompleted);
            await Assert.ThrowsAsync<InvalidOperationException>(() => bot.StartBot().WaitAsync(Limit));
        }
        finally { release.TrySetResult(true); }

        await stop.WaitAsync(Limit);
        // 不先等待 startup 或 Completion：Stop 返回时，这两个旧任务都必须已经结算。
        Assert.True(startup.IsCanceled);
        Assert.True(originalCompletion.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => startup.WaitAsync(Limit));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => originalCompletion.WaitAsync(Limit));
        Assert.True(fake.Socket.Disposed);
        Assert.Equal(0, disconnects);
        Assert.Equal(StartupCalls, fake.Calls);
    }

    /// <summary>确认模拟接收故障不否定已成功的握手，而是通过会话任务报告脱敏异常。</summary>
    /// <returns>在检查会话故障、断开次数和资源释放后完成的测试任务。</returns>
    [Fact]
    public async Task ReceiveFailureAfterStartupIsReportedByCompletionNotAsAHandshakeError()
    {
        var fake = new GatewayFixture();
        fake.Socket.ReadFailure = new WebSocketException($"{Secret} {Token}");
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        int disconnects = 0;
        bot.Events.DisconnectionHappened += (_, _) => disconnects++;

        await bot.StartBot().WaitAsync(Limit);
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => bot.Completion.WaitAsync(Limit));
        var faulted = bot.Completion;
        await bot.StopAsync().WaitAsync(Limit);
        Assert.Same(error, await Assert.ThrowsAsync<BotGatewayException>(() => faulted));

        Assert.DoesNotContain(Secret, error.ToString());
        Assert.DoesNotContain(Token, error.ToString());
        Assert.Equal(1, disconnects);
        Assert.True(fake.Socket.Disposed);
        Assert.Equal(StartupCalls, fake.Calls);
    }
}
