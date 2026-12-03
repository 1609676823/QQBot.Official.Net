using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>在同一个内存套接字上注入 Hello、READY 和关闭帧，并比较实际写入的假令牌与脱敏通知。</summary>
public class IdentifyTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private const string Hello = """{ "op":10, "d":{"heartbeat_interval":45001} }""";
    private const string Ready = """{"op":0,"t":"READY","s":1,"d":{}}""";
    private static readonly string[] Startup = [$"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}"];

    /// <summary>模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的分片 Hello 和重复 Hello，核对订阅和 shard 在启动时固定，以及成功写入后才发布的两路脱敏 Identify。</summary>
    /// <returns>在放行分片与写入、模拟会话结束并检查所有收发通知后完成的测试任务。</returns>
    [Fact]
    public async Task OnlyACompleteHelloTriggersOneIdentifyAndSuccessfulWriteNotifiesBothInterfaces()
    {
        var fake = new GatewayFixture();
        var socket = fake.Socket;
        // Even a complete-looking JSON document is not a complete WebSocket message without EndOfMessage.
        socket.EnqueueText(Encoding.UTF8.GetBytes(Hello), false);
        socket.EnqueueText(Encoding.UTF8.GetBytes(" "), true);
        socket.EnqueueText(Encoding.UTF8.GetBytes(Hello), true);
        socket.EnqueueText(Encoding.UTF8.GetBytes(Ready), true);
        socket.EnqueueClose();
        var finalFragment = new Gate();
        var handshake = new Gate();
        var writing = new Gate();
        socket.BeforeRead = (read, ct) => read == 2 ? finalFragment.Wait(ct) : Task.CompletedTask;
        socket.BeforeSend = writing.Wait;
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, async (uri, ct) =>
        {
            await handshake.Wait(ct);
            return await fake.Connect(uri, ct);
        });
        var events = new List<string>();
        var stream = new List<string>();
        var sentEvents = new List<string>();
        var sentStream = new List<string>();
        bot.Events.RawMessageReceived += (_, e) => events.Add(e.Text);
        bot.Events.RawMessageSent += (_, e) => sentEvents.Add(e.Text);
        bot.Events.DisconnectionHappened += (_, e) => events.Add("close:" + e.CloseStatus);
        using var raw = bot.RawMessageReceived.Subscribe(e => stream.Add(e.Text));
        using var sent = bot.RawMessageSent.Subscribe(e => sentStream.Add(e.Text));
        using var end = bot.DisconnectionHappened.Subscribe(e => stream.Add("close:" + e.CloseStatus));
        var selection = new List<Intent> { Intent.GUILD_MEMBERS, Intent.GROUP_AND_C2C_EVENT, Intent.GUILD_MEMBERS };
        int[] shard = [2, 4];
        try
        {
            var starting = bot.StartBot(selection, shard);
            await handshake.Entered.Task.WaitAsync(Limit);
            // 首个 Hello 尚未到达、握手尚未返回；不能保留调用方数组。
            shard[0] = 0;
            shard[1] = 1;
            handshake.Release();
            await starting.WaitAsync(Limit);
            await finalFragment.Entered.Task.WaitAsync(Limit);
            Assert.False(bot.Completion.IsCompleted); // Startup does not wait for Hello, Identify, or READY.
            Assert.Equal(0, socket.ApplicationSends);
            Assert.Empty(events);
            Assert.Empty(stream);
            // Caller changes its original list before Hello arrives. This session must retain the snapshot.
            selection.Clear();
            selection.Add(Intent.GUILDS);
            finalFragment.Release();
            await writing.Entered.Task.WaitAsync(Limit);
            Assert.Empty(sentEvents);
            Assert.Empty(sentStream);
            Assert.False(bot.Completion.IsCompleted);
        }
        finally
        {
            handshake.Release();
            finalFragment.Release();
            writing.Release();
        }
        await bot.Completion.WaitAsync(Limit);

        Assert.Equal(Startup, fake.Calls);
        Assert.Equal(1, socket.ApplicationSends);
        AssertIdentify(OnlyTextFrame(socket), $"QQBot {Token}", 33554434u, [2, 4]);
        var visible = Assert.Single(sentEvents);
        Assert.Equal(visible, Assert.Single(sentStream));
        AssertIdentify(visible, "QQBot [REDACTED]", 33554434u, [2, 4]);
        AssertNoCredentials(visible);
        Assert.Equal([Hello + " ", Hello, Ready, "close:NormalClosure"], events);
        Assert.Equal(events, stream);
        Assert.True(socket.Disposed);
    }

    /// <summary>验证畸形文本、非 Hello 报文和<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的 READY 均按原文下发，不触发 Identify 或发送通知。</summary>
    /// <returns>在模拟会话关闭并核对收发记录后完成的测试任务。</returns>
    [Fact]
    public async Task NonHelloTextIsStillDeliveredVerbatimAndDoesNotSendOrPublish()
    {
        string[] messages = ["", "not JSON", """{"op":"10"}""", """{"d":{"op":10}}""", Ready];
        var fake = new GatewayFixture();
        foreach (var message in messages) fake.Socket.EnqueueText(Encoding.UTF8.GetBytes(message), true);
        fake.Socket.EnqueueClose();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var received = new List<string>();
        var sends = 0;
        using var raw = bot.RawMessageReceived.Subscribe(e => received.Add(e.Text));
        using var sent = bot.RawMessageSent.Subscribe(_ => sends++);
        bot.Events.RawMessageSent += (_, _) => sends++;

        await bot.StartBot().WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);
        Assert.Equal(messages, received);
        Assert.Equal(0, fake.Socket.ApplicationSends);
        Assert.Equal(0, sends);
    }

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限</see>核对默认和显式空集合掩码；另选分片后停止，下一次省略 shard 恢复 [0,1]。</summary>
    /// <returns>在三次模拟连接结束并核对各自的写入和通知后完成的测试任务。</returns>
    [Fact]
    public async Task ExplicitRestartUsesNewTokenNewSocketAndExplicitEmptySelectionInsteadOfDefaults()
    {
        var fake = new GatewayFixture();
        var first = fake.Socket;
        first.EnqueueFragmentedMessage();
        first.EnqueueClose();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var published = new List<string>();
        using var sent = bot.RawMessageSent.Subscribe(e => published.Add(e.Text));

        await bot.StartBot().WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);
        const string nextToken = "fixture-token-with-\"quotes\"";
        fake.TokenResponse = JsonSerializer.Serialize(new { access_token = nextToken, expires_in = 123 });
        var second = fake.Socket = new FakeSocket(WebSocketState.Open);
        second.EnqueueFragmentedMessage();
        second.WaitForCancellationWhenEmpty = true;
        await bot.StartBot(Array.Empty<Intent>(), shard: [2, 4]).WaitAsync(Limit);
        await second.WaitingForFrame.Task.WaitAsync(Limit);
        await bot.StopAsync().WaitAsync(Limit);
        Assert.True(bot.Completion.IsCanceled);
        var third = fake.Socket = new FakeSocket(WebSocketState.Open);
        third.EnqueueFragmentedMessage();
        third.EnqueueClose();
        await bot.StartBot(Array.Empty<Intent>()).WaitAsync(Limit);
        await bot.Completion.WaitAsync(Limit);

        Assert.Equal(Startup.Concat(Startup).Concat(Startup), fake.Calls);
        AssertIdentify(OnlyTextFrame(first), $"QQBot {Token}", 1073741827u);
        AssertIdentify(OnlyTextFrame(second), $"QQBot {nextToken}", 0u, [2, 4]);
        AssertIdentify(OnlyTextFrame(third), $"QQBot {nextToken}", 0u);
        Assert.Collection(published,
            text => AssertIdentify(text, "QQBot [REDACTED]", 1073741827u),
            text => AssertIdentify(text, "QQBot [REDACTED]", 0u, [2, 4]),
            text => AssertIdentify(text, "QQBot [REDACTED]", 0u));
    }

    /// <summary>确认订阅集合为 null 或含 null 元素时，SDK 在调用模拟传输之前拒绝启动。</summary>
    /// <returns>在检查两次参数异常和空请求记录后完成的测试任务。</returns>
    [Fact]
    public async Task NullSelectionAndNullEntriesFailBeforeAnyConnectionAttempt()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.StartBot(null!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.StartBot([Intent.GUILDS, null!]));
        Assert.Empty(fake.Calls);
    }

    /// <summary>无效<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">Identify 分片</see>应在联网和占用生命周期之前被拒绝；不得替换空闲或正在运行的会话。</summary>
    /// <returns>所有非法数组被拒绝，且之后能正常启动并停止合法会话时完成。</returns>
    [Fact]
    public async Task InvalidShardCannotReserveAConnectionOrReplaceCompletion()
    {
        var fake = new GatewayFixture();
        fake.Socket.WaitForCancellationWhenEmpty = true;
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var idle = bot.Completion;
        int[][] invalid = [[], [0], [0, 1, 2], [0, 0], [0, -1], [-1, 4], [4, 4], [5, 4]];
        foreach (var shard in invalid)
        {
            var ex = await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.StartBot([], shard).WaitAsync(Limit));
            Assert.Equal("shard", ex.ParamName);
            Assert.Same(idle, bot.Completion);
        }
        Assert.Empty(fake.Calls);
        await bot.StartBot([], shard: null).WaitAsync(Limit);
        var active = bot.Completion;
        await fake.Socket.WaitingForFrame.Task.WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.StartBot([], [0, 0]).WaitAsync(Limit));
        Assert.Same(active, bot.Completion);
        Assert.False(active.IsCompleted);
        Assert.Equal(Startup, fake.Calls);
        await bot.StopAsync().WaitAsync(Limit);
    }

    /// <summary>模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的 Identify 发送失败或在写入中取消；两种接口均不误报成功，各报告一次断开。</summary>
    /// <param name="cancel">为 true 时取消等待中的写入；否则注入含假凭据的传输异常。</param>
    /// <returns>在检查会话的取消或失败状态、资源释放与通知次数后完成的测试任务。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendFailureOrCancellationNeverPublishesSentAndDisconnectsExactlyOnce(bool cancel)
    {
        var fake = new GatewayFixture();
        var socket = fake.Socket;
        socket.EnqueueFragmentedMessage();
        var writing = new Gate();
        socket.BeforeSend = cancel ? writing.Wait : _ => throw new WebSocketException($"{Token} {Secret}");
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        int eventSends = 0, streamSends = 0, eventEnds = 0, streamEnds = 0;
        bot.Events.RawMessageSent += (_, _) => eventSends++;
        bot.Events.DisconnectionHappened += (_, _) => eventEnds++;
        using var sent = bot.RawMessageSent.Subscribe(_ => streamSends++);
        using var end = bot.DisconnectionHappened.Subscribe(_ => streamEnds++);
        await bot.StartBot().WaitAsync(Limit);
        if (cancel)
        {
            await writing.Entered.Task.WaitAsync(Limit);
            await bot.StopAsync().WaitAsync(Limit);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => bot.Completion.WaitAsync(Limit));
            Assert.True(bot.Completion.IsCanceled);
        }
        else
        {
            var error = await Assert.ThrowsAsync<BotGatewayException>(() => bot.Completion.WaitAsync(Limit));
            AssertNoCredentials(error.ToString());
        }
        Assert.Equal(1, socket.ApplicationSends);
        Assert.Empty(socket.SentFrames);
        Assert.Equal(0, eventSends);
        Assert.Equal(0, streamSends);
        Assert.Equal(1, eventEnds);
        Assert.Equal(1, streamEnds);
        Assert.Equal(Startup, fake.Calls);
        Assert.True(socket.Disposed);
    }

    /// <summary>模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>的订阅拒绝关闭码，确认 SDK 报告原因，不调整订阅、不重试，也不泄露测试凭据。</summary>
    /// <param name="code">模拟网关的关闭码：4013 表示无效订阅，4014 表示没有权限。</param>
    /// <returns>在校验模拟写入、两种断开通知和最终异常后完成的测试任务。</returns>
    [Theory]
    [InlineData(4013)]
    [InlineData(4014)]
    public async Task RejectedSubscriptionFaultsWithCloseCodeAndNoRetryOrCredentialDisclosure(int code)
    {
        var fake = new GatewayFixture();
        fake.Socket.EnqueueFragmentedMessage();
        var status = (WebSocketCloseStatus)code;
        fake.Socket.EnqueueClose(status);
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var eventEnds = new List<WebSocketCloseStatus?>();
        var streamEnds = new List<WebSocketCloseStatus?>();
        bot.Events.DisconnectionHappened += (_, e) => eventEnds.Add(e.CloseStatus);
        using var end = bot.DisconnectionHappened.Subscribe(e => streamEnds.Add(e.CloseStatus));

        await bot.StartBot([Intent.DIRECT_MESSAGE]).WaitAsync(Limit);
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => bot.Completion.WaitAsync(Limit));
        Assert.Contains(code.ToString(), error.Message);
        AssertNoCredentials(error.ToString());
        Assert.Equal(status, Assert.Single(eventEnds));
        Assert.Equal(eventEnds, streamEnds);
        Assert.Equal(Startup, fake.Calls);
        AssertIdentify(OnlyTextFrame(fake.Socket), $"QQBot {Token}", 1u << 12);
        Assert.True(fake.Socket.Disposed);
    }

    /// <summary>要求模拟传输只成功写入一帧且为完整文本，供协议字段断言使用。</summary>
    /// <param name="socket">记录成功写入帧的内存套接字。</param>
    /// <returns>唯一出站文本帧的 UTF-8 解码结果。</returns>
    private static string OnlyTextFrame(FakeSocket socket)
    {
        var frame = Assert.Single(socket.SentFrames);
        Assert.Equal(WebSocketMessageType.Text, frame.Type);
        Assert.True(frame.Last);
        return frame.Text;
    }

    /// <summary>对照<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>核对 Identify 的 op、鉴权字段、订阅整数、分片和空属性对象。</summary>
    /// <param name="text">待检查的模拟网关出站文本或脱敏发送通知。</param>
    /// <param name="expectedToken">本次预期的 token 字段全文，为测试令牌或脱敏标记。</param>
    /// <param name="mask">本次会话预期的订阅位掩码。</param>
    /// <param name="expectedShard">期望的分片编号和总数；未指定时核对协议默认值 [0,1]。</param>
    private static void AssertIdentify(string text, string expectedToken, uint mask, int[]? expectedShard = null)
    {
        using var json = JsonDocument.Parse(text);
        var root = json.RootElement;
        Assert.Equal(2, root.GetProperty("op").GetInt32());
        var d = root.GetProperty("d");
        Assert.Equal(expectedToken, d.GetProperty("token").GetString());
        Assert.Equal(mask, d.GetProperty("intents").GetUInt32());
        Assert.Equal(expectedShard ?? new[] { 0, 1 }, d.GetProperty("shard").EnumerateArray().Select(x => x.GetInt32()).ToArray());
        Assert.Empty(d.GetProperty("properties").EnumerateObject());
        Assert.Equal(2, root.EnumerateObject().Count());
        Assert.Equal(4, d.EnumerateObject().Count());
    }

    /// <summary>检查诊断或通知文本不含测试应用 ID、密钥或令牌。</summary>
    /// <param name="text">调用方可见的通知文本或异常说明。</param>
    private static void AssertNoCredentials(string text)
    {
        Assert.DoesNotContain(AppId, text);
        Assert.DoesNotContain(Secret, text);
        Assert.DoesNotContain(Token, text);
    }

    /// <summary>在模拟读写的指定位置发出到达信号并暂停，使测试无需依赖延时推测执行顺序。</summary>
    private sealed class Gate
    {
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>报告模拟操作已到达控制点，并等待放行或取消。</summary>
        /// <param name="ct">用于终止当前等待的取消标记。</param>
        /// <returns>收到放行信号时完成、等待被取消时以取消状态结束的任务。</returns>
        public Task Wait(CancellationToken ct)
        {
            Entered.TrySetResult(true);
            return release.Task.WaitAsync(ct);
        }
        /// <summary>放行等待中的读写；重复放行不会重复完成任务。</summary>
        public void Release() => release.TrySetResult(true);
    }
}
