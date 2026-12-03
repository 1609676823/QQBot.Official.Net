using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>在内存传输上逐步推动<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关鉴权与心跳</see>：用真实 SDK 入口，手动控制读、写、关闭和计时边界。</summary>
public class HeartbeatTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45001}}""";
    private const string Ready = """{ "op":0, "s":1, "t":"READY", "d":{"session_id":"  不透明/id:🚀  "} }""";
    private const string NoSeq = """{"op":0,"t":"READY","d":{"session_id":"next"}}""";
    private const string Ack = """{ "op":11 }""";

    /// <summary>构造时不联网；检查构造器兼容性及托管启动、停止的完整公开签名，确保不再接受外部取消标记。</summary>
    /// <remarks>离线模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关连接</see>。</remarks>
    /// <returns>模拟启动关闭、所有构造器兼容性检查和客户端释放结束时完成。</returns>
    [Fact]
    public async Task ExistingConstructorsAndTokenFreeManagedLifecycleAreUsable()
    {
        Assert.NotNull(typeof(BotClient).GetConstructor([typeof(string), typeof(string), typeof(HttpClient)]));
        Assert.NotNull(typeof(BotClient).GetConstructor([typeof(string), typeof(string), typeof(HttpClient), typeof(Func<Uri, CancellationToken, Task<WebSocket>>)]));
        var starts = typeof(BotClient).GetMethods().Where(m => m.Name == nameof(BotClient.StartBot)).ToArray();
        Assert.Equal(2, starts.Length);
        Assert.All(starts, m => Assert.Equal(typeof(Task), m.ReturnType));
        Assert.NotNull(typeof(BotClient).GetMethod(nameof(BotClient.StartBot), Type.EmptyTypes));
        var withIntents = typeof(BotClient).GetMethod(nameof(BotClient.StartBot), [typeof(IEnumerable<Intent>), typeof(int[])]);
        Assert.NotNull(withIntents);
        var shard = withIntents.GetParameters()[1];
        Assert.Equal("shard", shard.Name);
        Assert.True(shard.IsOptional);
        Assert.Null(shard.DefaultValue);
        Assert.Equal(typeof(Task), typeof(BotClient).GetMethod(nameof(BotClient.StopAsync), Type.EmptyTypes)?.ReturnType);
        await using var publicRatio = new BotClient(AppId, Secret, heartbeatIntervalRatio: 0.9);
        var transport = new GatewayFixture();
        transport.Socket.EnqueueClose();
        using var http = new HttpClient(transport);
        await using var bot = new BotClient(AppId, Secret, http, transport.Connect);
        await bot.StopAsync().WaitAsync(Limit); // 从未启动：不联网，也不终态释放。
        Assert.Empty(transport.Calls);
        await bot.StartBot().WaitAsync(Limit);
        var normal = bot.Completion;
        await normal.WaitAsync(Limit);
        await bot.StopAsync().WaitAsync(Limit);
        Assert.Equal(TaskStatus.RanToCompletion, normal.Status);
        Assert.True(transport.Socket.Disposed);
    }

    /// <summary>覆盖<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">READY</see>前置条件、分片、重复、首包、ACK 和安静连接上三个周期；检查双通道原文和完整发送。</summary>
    /// <returns>四个心跳、正常关闭及关闭后再推进时钟均经核对后完成。</returns>
    [Fact]
    public async Task OnlyFirstCompleteValidReadyStartsOneImmediateAndThreePeriodicHeartbeats()
    {
        await using var f = new HeartbeatFixture();
        string[] invalid = ["not JSON", "[]", """{"op":0,"t":"READY","d":{}}""",
            """{"op":0,"t":"READY","d":{"session_id":null}}""", """{"op":0,"t":"READY","d":{"session_id":""}}""",
            """{"op":0,"t":"READY","d":{"session_id":"  "}}""", """{"op":0,"t":"READY","d":{"session_id":42}}""",
            """{"op":0,"t":"READY","d":[]}""", """{"op":1,"t":"READY","d":{"session_id":"no"}}""",
            """{"op":0,"t":"\ud800","d":{"session_id":"ignored"}}""", """{"op":0,"t":"READY","d":{"session_id":"\ud800"}}""",
            """{"op":"0","t":"READY","d":{"session_id":"no"}}""", """{"op":0,"t":"ready","d":{"session_id":"no"}}""",
            """{"op":0,"t":"READY","d":{"session_id":"must-not-start"},"\ud800":0}"""];
        // 含不可解码键的原文仍只发布一次。读取 s 若遇该键，不能用这条报文覆盖有效序号 251。
        string[] later = [Ready, """{"op":10,"d":{"heartbeat_interval":0}}""",
            """{"op":0,"t":"OTHER","s":251}""", Ack, """{"s":"888"}""",
            """{"s":997""", """{"s":998,"\ud800":0}"""];
        var socket = f.Transport.Socket;
        f.Feed(NoSeq, Hello);
        f.Feed(invalid);
        // 第一片内容甚至已经能解析成完整 JSON，仍不能提前启动。
        socket.EnqueueText(Encoding.UTF8.GetBytes(Ready), false);
        socket.EnqueueText(Encoding.UTF8.GetBytes(" "), true);
        f.Feed(later);
        socket.EnqueueClose();
        var fragment = new TestGate();
        var afterFirst = new TestGate();
        var closing = new TestGate();
        int lastFragment = invalid.Length + 4;
        socket.BeforeRead = (n, ct) => n == lastFragment ? fragment.Wait(ct)
            : n == lastFragment + 1 ? afterFirst.Wait(ct)
            : n == lastFragment + later.Length + 1 ? closing.Wait(ct) : Task.CompletedTask;
        await f.Bot.StartBot().WaitAsync(Limit);
        await fragment.Entered.WaitAsync(Limit);
        Assert.Single(socket.SentFrames); // Identify only; premature and invalid READY were inert.
        Assert.Equal(0, f.Clock.Scheduled);
        Assert.Equal(new[] { NoSeq, Hello }.Concat(invalid), f.EventIn.ToArray());
        fragment.Open();
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        AssertHeartbeat(socket.SentFrames[1].Text, null);
        // 暂不放行后续下行：首包不用 READY.s，但也没有清空它。
        Assert.Equal(36000, f.Clock.Interval(1));
        f.Clock.Tick(1).Open();
        await f.Clock.Tick(2).Entered.WaitAsync(Limit);
        AssertHeartbeat(socket.SentFrames[2].Text, 1);
        afterFirst.Open();
        await closing.Entered.WaitAsync(Limit);
        Assert.Equal(3, socket.ApplicationSends); // No extra reply to duplicate READY, Hello or ACK.
        for (int i = 2; i <= 3; i++)
        {
            Assert.Equal(36000, f.Clock.Interval(i));
            f.Clock.Tick(i).Open();
            await f.Clock.Tick(i + 1).Entered.WaitAsync(Limit);
            AssertHeartbeat(socket.SentFrames[i + 1].Text, 251);
        }
        closing.Open();
        await f.Bot.Completion.WaitAsync(Limit);
        f.Clock.Tick(4).Open();
        Assert.Equal(0, f.Clock.Active);
        Assert.Equal(4, f.Clock.Scheduled);
        Assert.Equal(5, socket.ApplicationSends);
        Assert.Equal(1, socket.CloseReplies);
        Assert.All(socket.SentFrames, frame => { Assert.Equal(WebSocketMessageType.Text, frame.Type); Assert.True(frame.Last); });
        Assert.Equal(new[] { NoSeq, Hello }.Concat(invalid).Concat([Ready + " "]).Concat(later), f.EventIn.ToArray());
        Assert.Equal(socket.SentFrames.Skip(1).Select(frame => frame.Text), f.EventOut.Skip(1));
        using var identify = JsonDocument.Parse(f.EventOut.First());
        Assert.Equal("QQBot [REDACTED]", identify.RootElement.GetProperty("d").GetProperty("token").GetString());
        AssertNotifications(f, 5);
    }

    /// <summary>验证两个活跃客户端分别按自己的系数和 Hello 计时，未有序号的首包为 JSON null；零间隔受下限约束。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">心跳报文</see>。</remarks>
    /// <returns>独立推进首个客户端、第二个客户端仍停在原周期以及两个会话释放后完成。</returns>
    [Fact]
    public async Task ClientsHaveIndependentClocksAndNoSequenceIsJsonNull()
    {
        await using var first = new HeartbeatFixture(0.9);
        await using var second = new HeartbeatFixture();
        first.Feed(Hello, NoSeq);
        second.Feed("""{"op":10,"d":{"heartbeat_interval":0}}""", NoSeq);
        first.Transport.Socket.WaitForCancellationWhenEmpty = second.Transport.Socket.WaitForCancellationWhenEmpty = true;
        await Task.WhenAll(first.Bot.StartBot(), second.Bot.StartBot()).WaitAsync(Limit);
        await Task.WhenAll(first.Clock.Tick(1).Entered, second.Clock.Tick(1).Entered).WaitAsync(Limit);
        Assert.Equal(40500, first.Clock.Interval(1));
        Assert.Equal(1000, second.Clock.Interval(1));
        first.Clock.Tick(1).Open();
        await first.Clock.Tick(2).Entered.WaitAsync(Limit);
        Assert.Equal(3, first.Transport.Socket.ApplicationSends);
        Assert.Equal(2, second.Transport.Socket.ApplicationSends);
        AssertHeartbeat(first.Transport.Socket.SentFrames[2].Text, null);
        AssertHeartbeat(second.Transport.Socket.SentFrames[1].Text, null);
        await first.Bot.StopAsync().WaitAsync(Limit);
        Assert.False(second.Bot.Completion.IsCompleted);
        await second.Bot.StopAsync().WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first.Bot.Completion.WaitAsync(Limit));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second.Bot.Completion.WaitAsync(Limit));
        AssertNotifications(first, 3);
        AssertNotifications(second, 2);
    }

    /// <summary>零和有限负系数仍按统一公式计算，在<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">网关心跳</see>使用的实际等待器上确认毫秒下限。</summary>
    /// <param name="ratio">产生非正周期的有限客户端系数。</param>
    /// <returns>观察到首个等待周期并取消会话后完成。</returns>
    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.8)]
    public async Task NonPositiveRatioClampsToMinimumInterval(double ratio)
    {
        await using var f = new HeartbeatFixture(ratio);
        f.Feed(Hello, Ready);
        f.Transport.Socket.WaitForCancellationWhenEmpty = true;
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        Assert.Equal(1000, f.Clock.Interval(1));
        await f.Bot.StopAsync().WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Bot.Completion.WaitAsync(Limit));
    }

    /// <summary>有效 READY 不能为缺失或类型错误的 Hello 周期兜底；保留 Identify，报脱敏网关异常，不发心跳。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关报文</see>。</remarks>
    /// <param name="hello">缺少合法间隔、仍可识别 op 的测试 Hello 原文。</param>
    /// <returns>断开、诊断及零心跳均经核对后完成。</returns>
    [Theory]
    [InlineData("""{"op":10}""")]
    [InlineData("""{"op":10,"d":{"heartbeat_interval":"0"}}""")]
    [InlineData("""{"op":10,"d":{"heartbeat_interval":null}}""")]
    public async Task UnusableIntervalFailsOnlyWhenReadyIsConfirmed(string hello)
    {
        await using var f = new HeartbeatFixture();
        var readyCount = 0;
        f.Bot.Events.Ready += (_, _) => readyCount++;
        f.Feed(hello, Ready);
        f.Transport.Socket.WaitForCancellationWhenEmpty = true;
        await f.Bot.StartBot().WaitAsync(Limit);
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => f.Bot.Completion.WaitAsync(Limit));
        Assert.DoesNotContain("不透明", error.ToString());
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.Equal(new[] { hello, Ready }, f.EventIn.ToArray());
        Assert.Single(f.Transport.Socket.SentFrames);
        Assert.Equal(0, f.Clock.Scheduled);
        Assert.Equal(0, readyCount);
        AssertNotifications(f, 1);
    }

    /// <summary>同时放行十个启动请求，保持胜出的连接在线直至检查请求数，拒绝其余九个而不伤及现有会话。</summary>
    /// <remarks>离线模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关会话</see>。</remarks>
    /// <returns>在唯一握手及其正常心跳得到验证、调用方取消会话后完成。</returns>
    [Fact]
    public async Task TenConcurrentStartsProduceOneConnectedHeartbeatSession()
    {
        await using var f = new HeartbeatFixture();
        f.Feed(Hello, Ready);
        f.Transport.Socket.WaitForCancellationWhenEmpty = true;
        var start = new TestGate();
        var contenders = Enumerable.Range(0, 10).Select(async _ =>
        {
            await start.Wait(CancellationToken.None);
            return await Record.ExceptionAsync(() => f.Bot.StartBot());
        }).ToArray();
        start.Open();
        var all = Task.WhenAll(contenders);
        await all.WaitAsync(Limit);
        var results = await all;
        Assert.Single(results, ex => ex is null);
        Assert.Equal(9, results.Count(ex => ex is InvalidOperationException));
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}" }, f.Transport.Calls);
        Assert.False(f.Bot.Completion.IsCompleted);
        await f.Bot.StopAsync().WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Bot.Completion.WaitAsync(Limit));
        AssertNotifications(f, 2);
    }

    /// <summary>StopAsync 后显式复用同一客户端和原有订阅；新连接使用新订阅掩码、Hello 周期和序号，不受旧停止影响。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关鉴权和心跳</see>。</remarks>
    /// <param name="nextReady">新连接的合法 READY，可能不带序号。</param>
    /// <param name="nextSequence">新连接第二包应使用的序号或 JSON null。</param>
    /// <returns>两次会话均已按其自身输入收尾、旧时钟不再发送后完成。</returns>
    [Theory]
    [InlineData(NoSeq, null)]
    [InlineData("""{"op":0,"t":"READY","s":9,"d":{"session_id":"next"}}""", 9L)]
    public async Task ExplicitRestartRequiresNewReadyAndDiscardsOldSequenceAndInterval(string nextReady, long? nextSequence)
    {
        await using var f = new HeartbeatFixture();
        var first = f.Transport.Socket;
        f.Feed(Hello, Ready);
        first.WaitForCancellationWhenEmpty = true;
        await f.Bot.StartBot([Intent.GUILDS]).WaitAsync(Limit);
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        Assert.Equal(36000, f.Clock.Interval(1));
        AssertHeartbeat(first.SentFrames[1].Text, null);
        var oldSession = f.Bot.Completion;
        await Task.WhenAll(f.Bot.StopAsync(), f.Bot.StopAsync()).WaitAsync(Limit);
        Assert.True(oldSession.IsCanceled);
        using var oldIdentify = JsonDocument.Parse(first.SentFrames[0].Text);
        Assert.Equal(Intent.GUILDS.Mask, oldIdentify.RootElement.GetProperty("d").GetProperty("intents").GetUInt32());
        AssertNotifications(f, 2);
        const string nextToken = "offline-second-session";
        f.Transport.TokenResponse = JsonSerializer.Serialize(new { access_token = nextToken, expires_in = 120 });
        var next = f.Transport.Socket = new FakeSocket(WebSocketState.Open);
        f.Feed("""{"op":10,"d":{"heartbeat_interval":30000}}""", """{"op":0,"t":"READY","d":{}}""", nextReady);
        next.EnqueueClose();
        var newReady = new TestGate();
        var newClose = new TestGate();
        next.BeforeRead = (i, ct) => i == 3 ? newReady.Wait(ct) : i == 4 ? newClose.Wait(ct) : Task.CompletedTask;
        await f.Bot.StartBot([Intent.DIRECT_MESSAGE]).WaitAsync(Limit);
        await newReady.Entered.WaitAsync(Limit);
        f.Clock.Tick(1).Open();
        Assert.Equal(2, first.ApplicationSends);
        Assert.Single(next.SentFrames);
        using var newIdentify = JsonDocument.Parse(next.SentFrames[0].Text);
        Assert.Equal(Intent.DIRECT_MESSAGE.Mask, newIdentify.RootElement.GetProperty("d").GetProperty("intents").GetUInt32());
        Assert.Equal("QQBot " + nextToken, newIdentify.RootElement.GetProperty("d").GetProperty("token").GetString());
        Assert.Equal(1, f.Clock.Scheduled);
        Assert.NotSame(oldSession, f.Bot.Completion);
        newReady.Open();
        await f.Clock.Tick(2).Entered.WaitAsync(Limit);
        Assert.Equal(24000, f.Clock.Interval(2));
        AssertHeartbeat(next.SentFrames[1].Text, null);
        f.Clock.Tick(2).Open();
        await f.Clock.Tick(3).Entered.WaitAsync(Limit);
        AssertHeartbeat(next.SentFrames[2].Text, nextSequence);
        newClose.Open();
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Equal(2, first.ApplicationSends);
        Assert.Equal(3, next.ApplicationSends);
        Assert.Equal(new[] { "sent", "sent", "end", "sent", "sent", "sent", "end" }, f.EventOrder.ToArray());
        Assert.Equal(f.EventOrder.ToArray(), f.StreamOrder.ToArray());
        Assert.Equal(f.EventOut.ToArray(), f.StreamOut.ToArray());
        Assert.All(f.EventOut, notification => Assert.DoesNotContain(nextToken, notification));
        Assert.True(oldSession.IsCanceled);
        Assert.Equal(0, f.Clock.Active);
    }

    /// <summary>在<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">首个心跳</see>发送事件中仅请求停止，在回调外等停，确保不会死锁或丢失观察序列的通知。</summary>
    /// <returns>在确认 Stop 成功、会话已取消且两路各有一次断开后完成。</returns>
    [Fact]
    public async Task SentHandlerCanRequestStopAndAwaitItOutsideTheCallback()
    {
        await using var f = new HeartbeatFixture();
        f.Feed(Hello, Ready);
        f.Transport.Socket.WaitForCancellationWhenEmpty = true;
        var requested = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Bot.Events.RawMessageSent += (_, e) =>
        {
            using var message = JsonDocument.Parse(e.Text);
            if (message.RootElement.GetProperty("op").GetInt32() == 1)
                requested.TrySetResult(f.Bot.StopAsync());
        };
        await f.Bot.StartBot().WaitAsync(Limit);
        var session = f.Bot.Completion;
        await requested.Task.Unwrap().WaitAsync(Limit);
        Assert.True(session.IsCanceled);
        AssertNotifications(f, 2);
    }

    /// <summary>阻塞首个<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">心跳</see>写入。用对端关闭、停止、释放或并发停止和释放打断它，检查清理必须等到双方退出。</summary>
    /// <param name="stopKind">触发会话收尾的动作。</param>
    /// <returns>门闩放行并核对原始完成状态及一次断开后完成。</returns>
    [Theory]
    [InlineData("remote")]
    [InlineData("stop")]
    [InlineData("dispose")]
    [InlineData("stop-and-dispose")]
    public async Task EndingWhileHeartbeatWriteIsBlockedDrainsWriteBeforeDisconnect(string stopKind)
    {
        await using var f = new HeartbeatFixture();
        var socket = f.Transport.Socket;
        f.Feed(Hello, Ready);
        var closeFrame = new TestGate();
        var sending = new TestGate();
        var unwinding = new TestGate();
        var closeReply = new TestGate();
        if (stopKind == "remote")
        {
            socket.EnqueueClose();
            socket.BeforeRead = (n, ct) => n == 3 ? closeFrame.Wait(ct) : Task.CompletedTask;
            socket.BeforeClose = closeReply.Wait;
        }
        else socket.WaitForCancellationWhenEmpty = true;
        socket.BeforeSend = async ct =>
        {
            if (socket.ApplicationSends == 1) return;
            try { await sending.Wait(ct); }
            finally { await unwinding.Wait(CancellationToken.None); }
        };
        await f.Bot.StartBot().WaitAsync(Limit);
        Task session = f.Bot.Completion;
        Task cleanup = Task.CompletedTask;
        try
        {
            await sending.Entered.WaitAsync(Limit);
            Assert.Single(f.EventOut);
            Assert.Single(f.StreamOut);
            if (stopKind == "remote") closeFrame.Open();
            else cleanup = stopKind == "dispose" ? f.Bot.DisposeAsync().AsTask() : f.Bot.StopAsync();
            await unwinding.Entered.WaitAsync(Limit);
            if (stopKind != "remote") Assert.False(cleanup.IsCompleted);
            if (stopKind == "stop-and-dispose")
            {
                var duplicate = f.Bot.StopAsync();
                var disposal = f.Bot.DisposeAsync().AsTask();
                Assert.False(duplicate.IsCompleted);
                Assert.False(disposal.IsCompleted);
                await Assert.ThrowsAsync<ObjectDisposedException>(() => f.Bot.StartBot().WaitAsync(Limit));
                cleanup = Task.WhenAll(cleanup, duplicate, disposal);
            }
            Assert.False(session.IsCompleted);
            Assert.DoesNotContain("end", f.EventOrder);
            Assert.False(socket.Disposed);
            Assert.False(closeReply.Entered.IsCompleted);
            unwinding.Open();
            if (stopKind == "remote")
            {
                await closeReply.Entered.WaitAsync(Limit);
                Assert.False(session.IsCompleted);
                closeReply.Open();
                await session.WaitAsync(Limit);
                Assert.Equal(1, socket.CloseReplies);
            }
            else
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => session.WaitAsync(Limit));
                Assert.True(session.IsCanceled);
                await cleanup.WaitAsync(Limit);
            }
        }
        finally { unwinding.Open(); closeReply.Open(); closeFrame.Open(); sending.Open(); }
        Assert.Equal(2, socket.ApplicationSends);
        Assert.Single(socket.SentFrames);
        Assert.Equal(0, f.Clock.Scheduled);
        AssertNotifications(f, 1);
    }

    /// <summary>周期心跳写失败会唤醒挂起的接收；即使调用方紧接着取消，已故障的写入也不能被误报为普通取消。</summary>
    /// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack">心跳报文</see>。</remarks>
    /// <param name="cancelAfterFault">为 true 时，在写任务已故障而 SDK 尚未观察它的确定性边界请求 StopAsync；不在同步回调内阻塞。</param>
    /// <returns>收发表都退出、Completion 故障且两路未发布失败帧后完成。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedPeriodicWriteWakesIdleReceiverAndRemainsAFault(bool cancelAfterFault)
    {
        await using var f = new HeartbeatFixture();
        var socket = f.Transport.Socket;
        f.Feed(Hello, Ready);
        socket.WaitForCancellationWhenEmpty = true;
        Task cleanup = Task.CompletedTask;
        bool observedFaultBeforeCancellation = false;
        socket.BeforeSend = _ => socket.ApplicationSends == 3
            ? Task.FromException(new WebSocketException($"{Token} {Secret}")) : Task.CompletedTask;
        socket.OnSendTaskCreated = send =>
        {
            if (!cancelAfterFault || socket.ApplicationSends != 3) return;
            observedFaultBeforeCancellation = send.IsFaulted;
            cleanup = f.Bot.StopAsync();
        };
        await f.Bot.StartBot().WaitAsync(Limit);
        await Task.WhenAll(socket.WaitingForFrame.Task, f.Clock.Tick(1).Entered).WaitAsync(Limit);
        f.Clock.Tick(1).Open();
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => f.Bot.Completion.WaitAsync(Limit));
        await cleanup.WaitAsync(Limit);
        Assert.Equal(cancelAfterFault, observedFaultBeforeCancellation);
        Assert.Contains("心跳", error.Message);
        Assert.True(f.Bot.Completion.IsFaulted);
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.Equal(3, socket.ApplicationSends);
        Assert.Equal(2, socket.SentFrames.Count);
        AssertNotifications(f, 2);
    }

    /// <summary>显式调用低层建连和监听时，<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">Hello、READY 和 ACK</see>仅原文下发，不触发自动写入，所有权仍属调用方。</summary>
    /// <returns>模拟监听正常返回且确认无 Identify 或心跳后完成。</returns>
    [Fact]
    public async Task LowLevelListenerDoesNotStartAuthenticationOrHeartbeat()
    {
        await using var f = new HeartbeatFixture();
        f.Feed(Hello, Ready, Ack);
        f.Transport.Socket.EnqueueClose();
        using var socket = await f.Bot.ConnectGatewayAsync();
        await f.Bot.ListenAsync(socket).WaitAsync(Limit);
        Assert.Equal(new[] { Hello, Ready, Ack }, f.EventIn.ToArray());
        Assert.Equal(f.EventIn.ToArray(), f.StreamIn.ToArray());
        Assert.Equal(new[] { "end" }, f.EventOrder.ToArray());
        Assert.Equal(f.EventOrder.ToArray(), f.StreamOrder.ToArray());
        Assert.False(f.Transport.Socket.Disposed);
        Assert.Equal(0, f.Transport.Socket.ApplicationSends);
        Assert.Equal(0, f.Clock.Scheduled);
    }

    /// <summary>解析实际出站的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">心跳</see>，检查仅有 op 和 d，区分整数和 JSON null。</summary>
    /// <param name="text">完整的实际发送文本。</param>
    /// <param name="expected">期望序号，为 null 时必须是 JSON null。</param>
    private static void AssertHeartbeat(string text, long? expected)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        Assert.Equal(2, root.EnumerateObject().Count());
        Assert.Equal(1, root.GetProperty("op").GetInt32());
        var d = root.GetProperty("d");
        if (expected.HasValue) Assert.Equal(expected.Value, d.GetInt64());
        else Assert.Equal(JsonValueKind.Null, d.ValueKind);
    }

    /// <summary>在单会话已结束后比较事件和序列，断开通知必须恰好一次且位于所有成功发送之后。</summary>
    /// <param name="f">已订阅两种接口的测试夹具。</param>
    /// <param name="successful">包括 Identify 在内的成功发送数。</param>
    private static void AssertNotifications(HeartbeatFixture f, int successful)
    {
        Assert.Equal(Enumerable.Repeat("sent", successful).Concat(["end"]), f.EventOrder.ToArray());
        Assert.Equal(f.EventOrder.ToArray(), f.StreamOrder.ToArray());
        Assert.Equal(f.EventIn.ToArray(), f.StreamIn.ToArray());
        Assert.Equal(f.EventOut.ToArray(), f.StreamOut.ToArray());
        Assert.All(f.EventOut, s => { Assert.DoesNotContain(Token, s); Assert.DoesNotContain(Secret, s); });
        Assert.False(f.Transport.Socket.OverlappingWrites);
        Assert.True(f.Transport.Socket.Disposed);
        Assert.Equal(0, f.Clock.Active);
    }
}
