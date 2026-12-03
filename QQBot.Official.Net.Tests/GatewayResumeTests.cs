using System.Net.WebSockets;
using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>在同一客户端上更换假套接字，区分重新鉴权、恢复并补发、服务端要求重连和未收到关闭帧。</summary>
public sealed class GatewayResumeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45000}}""";
    private const string Ready = """{"op":0,"t":"READY","s":1,"d":{"session_id":"private-fixture-session"}}""";
    private const string LastDispatch = """{"op":0,"t":"FUTURE_EVENT","s":4294967301,"d":{}}""";
    private const string Replay = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","s":4294967302,"d":{"id":"replayed","content":"offline test"}}""";
    private const string Resumed = """{"op":0,"t":"RESUMED","s":4294967303,"d":""}""";
    private const string SessionId = "private-fixture-session";
    private const string RenewedToken = "offline-new-token-never-log";

    /// <summary>握手不等于恢复；读完补发消息后才确认 RESUMED，心跳周期取本次 Hello，发送通知不透露新令牌或私有会话号。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html">WebSocket 恢复登录态</see>。</remarks>
    /// <returns>验证第一次鉴权、恢复线包、重放业务事件和恢复后心跳，关闭两个假套接字后完成。</returns>
    [Fact]
    public async Task ResumeUsesNewTokenAndLastProcessedSequenceAndConfirmsAfterReplay()
    {
        await using var f = new HeartbeatFixture();
        int readyCount = 0;
        var replayed = new List<string?>();
        f.Bot.Events.Ready += (_, _) => readyCount++;
        f.Bot.Events.GroupAtMessageReceived += (_, e) => replayed.Add(e.realJsonstring);
        await OpenAndDisconnect(f);
        using var identify = JsonDocument.Parse(f.Transport.Socket.SentFrames.First().Text);
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());
        Assert.Equal("QQBot " + Token, identify.RootElement.GetProperty("d").GetProperty("token").GetString());
        var firstEstablished = f.Bot.SessionEstablished;
        await firstEstablished.WaitAsync(Limit);

        var socket = f.Transport.Socket = new FakeSocket(WebSocketState.Open);
        f.Transport.TokenResponse = JsonSerializer.Serialize(new { access_token = RenewedToken, expires_in = "123" });
        f.Feed("""{"op":10,"d":{"heartbeat_interval":30000}}""", Replay, Resumed);
        socket.EnqueueClose();
        var beforeResumed = new TestGate();
        var beforeClose = new TestGate();
        socket.BeforeRead = (n, ct) => n == 3 ? beforeResumed.Wait(ct) : n == 4 ? beforeClose.Wait(ct) : Task.CompletedTask;
        await f.Bot.ResumeBot().WaitAsync(Limit);

        await beforeResumed.Entered.WaitAsync(Limit);
        var restored = f.Bot.SessionEstablished;
        Assert.NotSame(firstEstablished, restored);
        Assert.False(restored.IsCompleted);
        Assert.Equal(new[] { Replay }, replayed.ToArray());
        using var resume = JsonDocument.Parse(socket.SentFrames.First().Text);
        Assert.Equal(6, resume.RootElement.GetProperty("op").GetInt32());
        var body = resume.RootElement.GetProperty("d");
        Assert.Equal("QQBot " + RenewedToken, body.GetProperty("token").GetString());
        Assert.Equal(SessionId, body.GetProperty("session_id").GetString());
        Assert.Equal(4294967301L, body.GetProperty("seq").GetInt64());

        beforeResumed.Open();
        await restored.WaitAsync(Limit);
        await beforeClose.Entered.WaitAsync(Limit);
        await f.Clock.Tick(2).Entered.WaitAsync(Limit);
        Assert.Equal(24000, f.Clock.Interval(2));
        f.Clock.Tick(2).Open();
        await f.Clock.Tick(3).Entered.WaitAsync(Limit);
        using var heartbeat = JsonDocument.Parse(socket.SentFrames.Last().Text);
        Assert.Equal(1, heartbeat.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(4294967303L, heartbeat.RootElement.GetProperty("d").GetInt64());
        beforeClose.Open();
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Equal(1, readyCount); // RESUMED 不是新会话 READY。
        Assert.Equal(0, f.Clock.Active);
        Assert.Equal(f.EventOut.ToArray(), f.StreamOut.ToArray());
        var opcodes = socket.SentFrames.Select(frame => GetOpcode(frame.Text)).ToArray();
        Assert.Equal(1, opcodes.Count(op => op == 6));
        Assert.DoesNotContain(2, opcodes);
        foreach (var text in f.EventOut)
        {
            Assert.DoesNotContain(Token, text);
            Assert.DoesNotContain(RenewedToken, text);
            Assert.DoesNotContain(SessionId, text);
        }
        var notice = Assert.Single(f.EventOut, text => GetOpcode(text) == 6);
        using var notification = JsonDocument.Parse(notice);
        var safe = notification.RootElement.GetProperty("d");
        Assert.Equal("QQBot [REDACTED]", safe.GetProperty("token").GetString());
        Assert.Equal("[REDACTED]", safe.GetProperty("session_id").GetString());
        Assert.Equal(4294967301L, safe.GetProperty("seq").GetInt64());
    }

    /// <summary>网关要求重连时保留会话；恢复收到明确无效通知时不再复用旧游标，下一次显式启动新会话。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html">OpCode 7、9 和恢复登录态</see>。</remarks>
    /// <returns>三条连接均退出，不需要真实计时或联网。</returns>
    [Fact]
    public async Task ReconnectRequestPreservesCheckpointAndRejectedResumeAllowsFreshIdentify()
    {
        await using var f = new HeartbeatFixture();
        var disconnected = new List<DisconnectionEventArgs>();
        f.Bot.Events.DisconnectionHappened += (_, e) => disconnected.Add(e);
        f.Feed(Hello, Ready, LastDispatch, """{"op":7}""");
        f.Transport.Socket.WaitForCancellationWhenEmpty = true; // 网关不再发 Close 帧。
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.True(f.Bot.ReconnectRequested);
        Assert.True(f.Bot.CanResume);
        Assert.False(Assert.Single(disconnected).ReceivedCloseFrame);

        f.Transport.Socket = new FakeSocket(WebSocketState.Open) { WaitForCancellationWhenEmpty = true };
        f.Feed(Hello, """{"op":9,"d":false}""");
        await f.Bot.ResumeBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.True(f.Bot.ResumeRejected);
        Assert.False(f.Bot.CanResume);
        Assert.Equal(6, GetOpcode(Assert.Single(f.Transport.Socket.SentFrames).Text));
        Assert.True(f.Bot.SessionEstablished.IsFaulted || f.Bot.SessionEstablished.IsCanceled);
        Assert.False(disconnected[1].ReceivedCloseFrame);
        var calls = f.Transport.Calls.Count;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Bot.ResumeBot());
        Assert.Equal(calls, f.Transport.Calls.Count); // 没有游标，不能发起无意义的恢复连接。

        await OpenAndDisconnect(f, newSocket: true);
        Assert.False(f.Bot.ResumeRejected);
        Assert.False(f.Bot.ReconnectRequested);
        Assert.Equal(2, GetOpcode(f.Transport.Socket.SentFrames.First().Text));
    }

    /// <summary>没看见 READY（或缺少它的有效 seq）时不能 Resume，也不能把一次成功握手当作可恢复的游标。</summary>
    /// <param name="last">握手后接收的无效或不含序号的 READY。</param>
    /// <returns>在未保存游标的情况下验证 Resume 在联网前被拒绝。</returns>
    [Theory]
    [InlineData("""{"op":0,"t":"READY","s":7,"d":{}}""")]
    [InlineData("""{"op":0,"t":"READY","d":{"session_id":"offline"}}""")]
    public async Task ResumeRequiresBothSessionIdAndSequence(string last)
    {
        await using var f = new HeartbeatFixture();
        f.Feed(Hello, last);
        f.Transport.Socket.EnqueueClose();
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.False(f.Bot.CanResume);
        var calls = f.Transport.Calls.Count;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Bot.ResumeBot());
        Assert.Equal(calls, f.Transport.Calls.Count);
    }

    /// <summary>网关心跳报告最近收到的整数 s；被忽略的下行原文并未完成业务分派，不能借该 s 推进下次 Resume 的游标。</summary>
    /// <param name="skipped">带同一个较大序号、但不构成可接受分派的报文。</param>
    /// <returns>两条真实 SDK 会话在内存网关上退出，比较各自线上心跳序号与恢复游标后完成。</returns>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html">心跳及恢复登录态</see>。</remarks>
    [Theory]
    [InlineData("""{"op":0,"s":4294967302,"d":{}}""")]
    [InlineData("""{"op":0,"t":"READY","s":4294967302,"d":{}}""")]
    [InlineData("""{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","s":4294967302,"d":{"id":"filtered","content":"   "}}""")]
    public async Task UnprocessedDispatchChangesHeartbeatButNotResumeCursor(string skipped)
    {
        await using var f = new HeartbeatFixture();
        int readyCount = 0, chatCount = 0;
        f.Bot.Events.Ready += (_, _) => readyCount++;
        f.Bot.Events.GroupAtMessageReceived += (_, _) => chatCount++;
        var first = f.Transport.Socket;
        f.Feed(Hello, Ready, LastDispatch, skipped);
        first.EnqueueClose((WebSocketCloseStatus)4009, "Session timed out");
        var closing = new TestGate();
        first.BeforeRead = (n, ct) => n == 5 ? closing.Wait(ct) : Task.CompletedTask;
        await f.Bot.StartBot().WaitAsync(Limit);
        await closing.Entered.WaitAsync(Limit);
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        f.Clock.Tick(1).Open();
        await f.Clock.Tick(2).Entered.WaitAsync(Limit);
        using var heartbeat = JsonDocument.Parse(first.SentFrames.Last().Text);
        Assert.Equal(1, GetOpcode(first.SentFrames.Last().Text));
        Assert.Equal(4294967302L, heartbeat.RootElement.GetProperty("d").GetInt64());
        Assert.Equal(1, readyCount);
        Assert.Equal(0, chatCount);
        Assert.Contains(skipped, f.EventIn);
        closing.Open();
        await f.Bot.Completion.WaitAsync(Limit);

        var next = f.Transport.Socket = new FakeSocket(WebSocketState.Open);
        f.Feed(Hello, Resumed);
        next.EnqueueClose();
        await f.Bot.ResumeBot().WaitAsync(Limit);
        await f.Bot.SessionEstablished.WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        using var resume = JsonDocument.Parse(next.SentFrames.First().Text);
        Assert.Equal(6, resume.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(4294967301L, resume.RootElement.GetProperty("d").GetProperty("seq").GetInt64());
    }

    /// <summary>恢复包写入失败时不发布“已发送”或“已恢复”，底层异常与合成令牌均不进入公开诊断。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html">WebSocket 恢复登录态</see>。</remarks>
    /// <returns>假套接字拒绝恢复包后，验证公开任务、收发事件及脱敏异常。</returns>
    [Fact]
    public async Task FailedResumeWriteDoesNotPublishSentOrEstablishSession()
    {
        await using var f = new HeartbeatFixture();
        await OpenAndDisconnect(f);
        int priorSends = f.EventOut.Count;
        f.Transport.Socket = new FakeSocket(WebSocketState.Open)
        {
            BeforeSend = _ => Task.FromException(new WebSocketException(Token + " " + Secret)),
            WaitForCancellationWhenEmpty = true
        };
        f.Feed(Hello);
        await f.Bot.ResumeBot().WaitAsync(Limit);
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => f.Bot.Completion.WaitAsync(Limit));
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.Empty(f.Transport.Socket.SentFrames);
        Assert.Equal(priorSends, f.EventOut.Count);
        Assert.Equal(priorSends, f.StreamOut.Count);
        Assert.True(f.Bot.SessionEstablished.IsFaulted || f.Bot.SessionEstablished.IsCanceled);
    }

    /// <summary>取令牌就卡住时，一次重连的自定义启动时限会取消挂起请求；不必等待默认 30 秒，也不假造断开帧。</summary>
    /// <returns>在假 HTTP 传输观察到计时取消，检查无新连接及无伪断开通知后完成。</returns>
    [Fact]
    public async Task ResumeStartupTimeoutCancelsStalledDiscoveryBeforeOpeningAnotherSocket()
    {
        await using var f = new HeartbeatFixture();
        Assert.Equal(TimeSpan.FromSeconds(30), f.Bot.StartupTimeout);
        Assert.Throws<ArgumentOutOfRangeException>(() => f.Bot.StartupTimeout = TimeSpan.Zero);
        await OpenAndDisconnect(f);
        var tokenPost = new TestGate();
        f.Transport.BeforeHttpResponse = (url, ct) => url == TokenUrl ? tokenPost.Wait(ct) : Task.CompletedTask;
        f.Bot.StartupTimeout = TimeSpan.FromMilliseconds(150);
        int calls = f.Transport.Calls.Count;
        int disconnects = 0;
        f.Bot.Events.DisconnectionHappened += (_, _) => disconnects++;
        var attempt = f.Bot.ResumeBot();
        await tokenPost.Entered.WaitAsync(Limit);
        await Assert.ThrowsAsync<BotGatewayException>(() => attempt.WaitAsync(Limit));
        Assert.Equal(new[] { "POST " + TokenUrl }, f.Transport.Calls.Skip(calls));
        Assert.Equal(0, disconnects);
    }

    /// <summary>两种通知看到同一个真实关闭事件；关闭帧是否存在独立于可选状态码，故障无帧时不推断码或说明。</summary>
    /// <param name="frame">为真时接收 Close 帧，否则模拟远端不握手直接断线。</param>
    /// <param name="code">假对端实际发送的数字关闭码，可缺省。</param>
    /// <param name="reason">实际对端说明，用敏感夹具验证不会泄漏。</param>
    /// <param name="safeReason">期望的安全说明，或无说明时的 null。</param>
    /// <returns>监听结束后对比事件与序列结果。</returns>
    [Theory]
    [InlineData(true, 4009, "Session timed out", "Session timed out")]
    [InlineData(true, 4009, Secret, "[REDACTED]")]
    [InlineData(true, null, null, null)]
    [InlineData(false, null, null, null)]
    public async Task DisconnectionDistinguishesCloseFrameFromTransportLoss(bool frame, int? code, string? reason, string? safeReason)
    {
        await using var f = new HeartbeatFixture();
        var socket = f.Transport.Socket;
        if (frame) socket.EnqueueClose((WebSocketCloseStatus?)code, reason);
        else socket.ReadFailure = new WebSocketException(WebSocketError.ConnectionClosedPrematurely);
        var events = new List<DisconnectionEventArgs>();
        var stream = new List<DisconnectionEventArgs>();
        f.Bot.Events.DisconnectionHappened += (_, e) => events.Add(e);
        using var subscription = f.Bot.DisconnectionHappened.Subscribe(stream.Add);
        await f.Bot.StartBot().WaitAsync(Limit);
        if (frame) await f.Bot.Completion.WaitAsync(Limit);
        else await Assert.ThrowsAsync<BotGatewayException>(() => f.Bot.Completion.WaitAsync(Limit));
        var e = Assert.Single(events);
        Assert.Same(e, Assert.Single(stream));
        Assert.Equal(frame, e.ReceivedCloseFrame);
        Assert.Equal((WebSocketCloseStatus?)code, e.CloseStatus);
        Assert.Equal(safeReason, e.CloseReason);
    }

    /// <summary>用独立假网关执行一次 Identify，在服务端确认并派发一个大于 Int32 的序号后，以 4009 关闭。</summary>
    /// <param name="f">持续承载同一 Bot 与事件订阅的离线夹具。</param>
    /// <param name="newSocket">为真时先替换已经结束的上一条模拟套接字。</param>
    /// <returns>已确认会话、接收结束且可以显式恢复时完成。</returns>
    private static async Task OpenAndDisconnect(HeartbeatFixture f, bool newSocket = false)
    {
        if (newSocket) f.Transport.Socket = new FakeSocket(WebSocketState.Open);
        f.Feed(Hello, Ready, LastDispatch);
        f.Transport.Socket.EnqueueClose((WebSocketCloseStatus)4009, "Session timed out");
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        await f.Bot.SessionEstablished.WaitAsync(Limit);
        Assert.True(f.Bot.CanResume);
    }

    /// <summary>只提取模拟帧的数字操作码，断言不依赖序列化空白或字段顺序。</summary>
    /// <param name="text">由假 WebSocket 或脱敏发送通知记录的文本。</param>
    /// <returns>JSON 的 op 数值。</returns>
    private static int GetOpcode(string text)
    {
        using var payload = JsonDocument.Parse(text);
        return payload.RootElement.GetProperty("op").GetInt32();
    }
}
