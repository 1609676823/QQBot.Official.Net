using System.Net.WebSockets;
using System.Text;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>使用内存套接字检查<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>文本的低层监听：只报告收包与断开，不自动鉴权。</summary>
public class GatewayListenerTests
{
    /// <summary>验证事件与观察序列按顺序保留完整原文，丢弃半包，且均只报告一次断开。</summary>
    /// <returns>在模拟对端关闭并核对两种通知后完成的测试任务。</returns>
    [Fact]
    public async Task BothInterfacesExposeTheSameUnparsedMessagesInOrderAndOneDisconnection()
    {
        var bot = new BotClient(AppId, Secret);
        using var socket = new FakeSocket(WebSocketState.Open);
        socket.EnqueueFragmentedMessage();
        socket.EnqueueText([], true);
        socket.EnqueueText(Encoding.UTF8.GetBytes("not JSON"), true);
        socket.EnqueueText(Encoding.UTF8.GetBytes("incomplete and must not be published"), false);
        socket.EnqueueClose();

        var viaEvent = new List<string>();
        var viaStream = new List<string>();
        bot.Events.RawMessageReceived += (_, e) => viaEvent.Add("raw:" + e.Text);
        bot.Events.DisconnectionHappened += (_, e) => viaEvent.Add("end:" + e.CloseStatus);
        using var raw = bot.RawMessageReceived.Subscribe(e => viaStream.Add("raw:" + e.Text));
        using var end = bot.DisconnectionHappened.Subscribe(e => viaStream.Add("end:" + e.CloseStatus));

        await bot.ListenAsync(socket);

        Assert.Equal(["raw:" + FakeSocket.RawText, "raw:", "raw:not JSON", "end:NormalClosure"], viaEvent);
        Assert.Equal(viaEvent, viaStream);
        Assert.Equal(1, socket.CloseReplies);
        Assert.Equal(0, socket.ApplicationSends);
        Assert.False(socket.Disposed); // The caller still owns this transport.
    }

    /// <summary>确认同一客户端拒绝第二个监听，不把这次拒绝报告成已建立连接的断开。</summary>
    /// <returns>在取消首个监听并检查断开次数后完成的测试任务。</returns>
    [Fact]
    public async Task ConcurrentListenIsRejectedWithoutReportingADisconnection()
    {
        var bot = new BotClient(AppId, Secret);
        using var activeSocket = new FakeSocket(WebSocketState.Open) { WaitForCancellationWhenEmpty = true };
        using var otherSocket = new FakeSocket(WebSocketState.Open);
        using var stop = new CancellationTokenSource();
        int disconnects = 0;
        using var end = bot.DisconnectionHappened.Subscribe(_ => disconnects++);
        var active = bot.ListenAsync(activeSocket, stop.Token);
        try
        {
            await activeSocket.WaitingForFrame.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Assert.ThrowsAsync<InvalidOperationException>(() => bot.ListenAsync(otherSocket));
            await bot.StopAsync().WaitAsync(TimeSpan.FromSeconds(5)); // 低层监听和连接仍由调用者控制。
            Assert.Equal(0, disconnects);
            Assert.False(active.IsCompleted);
            Assert.False(activeSocket.Disposed);
        }
        finally
        {
            stop.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => active.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        Assert.Equal(1, disconnects);
    }

    /// <summary>确认第一个事件处理器抛出异常时，其他订阅者仍可收到原文和断开通知。</summary>
    /// <returns>在模拟接收结束并比较两组通知后完成的测试任务。</returns>
    [Fact]
    public async Task ThrowingFirstHandlersDoNotBlockRemainingSubscribers()
    {
        var bot = new BotClient(AppId, Secret);
        using var socket = new FakeSocket(WebSocketState.Open);
        socket.EnqueueFragmentedMessage();
        socket.EnqueueClose();
        var attempted = new List<string>();
        var delivered = new List<string>();
        bot.Events.RawMessageReceived += (_, e) =>
        {
            attempted.Add("raw:" + e.Text);
            throw new InvalidOperationException("Test subscriber failed.");
        };
        bot.Events.DisconnectionHappened += (_, e) =>
        {
            attempted.Add("end:" + e.CloseStatus);
            throw new InvalidOperationException("Test subscriber failed.");
        };
        using var raw = bot.RawMessageReceived.Subscribe(e => delivered.Add("raw:" + e.Text));
        using var end = bot.DisconnectionHappened.Subscribe(e => delivered.Add("end:" + e.CloseStatus));

        await bot.ListenAsync(socket);

        Assert.Equal(["raw:" + FakeSocket.RawText, "end:NormalClosure"], attempted);
        Assert.Equal(attempted, delivered);
    }

    /// <summary>确认退订事件与观察序列只移除相应回调，不影响仍然有效的订阅。</summary>
    /// <returns>在模拟会话结束并核对各处理器调用次数后完成的测试任务。</returns>
    [Fact]
    public async Task RemovingListenersDoesNotAffectOtherSubscribers()
    {
        var bot = new BotClient(AppId, Secret);
        using var socket = new FakeSocket(WebSocketState.Open);
        socket.EnqueueFragmentedMessage();
        socket.EnqueueClose();
        int removed = 0, kept = 0;
        EventHandler<RawMessageEventArgs> onRaw = (_, _) => removed++;
        EventHandler<DisconnectionEventArgs> onEnd = (_, _) => removed++;
        bot.Events.RawMessageReceived += onRaw;
        bot.Events.DisconnectionHappened += onEnd;
        var raw = bot.RawMessageReceived.Subscribe(_ => removed++);
        var end = bot.DisconnectionHappened.Subscribe(_ => removed++);
        var observer = new CountingObserver();
        var duplicate = bot.Events.ReceivedStream.Subscribe(observer);
        using var keptRaw = bot.RawMessageReceived.Subscribe(observer);
        using var keptEnd = bot.DisconnectionHappened.Subscribe(_ => kept++);

        bot.Events.RawMessageReceived -= onRaw;
        bot.Events.DisconnectionHappened -= onEnd;
        raw.Dispose();
        end.Dispose();
        duplicate.Dispose();
        duplicate.Dispose(); // 同一观察者的另一份订阅不能被这个旧句柄移除。
        await bot.ListenAsync(socket);

        Assert.Equal(0, removed);
        Assert.Equal(1, kept);
        Assert.Equal(1, observer.Count);
    }

    /// <summary>为同一个观察者多次订阅，独立核对各个退订句柄的作用域。</summary>
    private sealed class CountingObserver : IObserver<RawMessageEventArgs>
    {
        internal int Count { get; private set; }
        /// <inheritdoc/>
        public void OnNext(RawMessageEventArgs value) => Count++;
        /// <inheritdoc/>
        public void OnCompleted() { }
        /// <inheritdoc/>
        public void OnError(Exception error) { }
    }

    /// <summary>模拟半包期间取消或接收失败，确认不发布残缺文本，且两种接口各报告一次断开。</summary>
    /// <param name="cancel">为 true 时取消监听；否则注入模拟读取异常。</param>
    /// <returns>在检查中断结果和通知次数后完成的测试任务。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterruptedPartialMessageIsDiscardedAndBothInterfacesNotifyExactlyOnce(bool cancel)
    {
        var bot = new BotClient(AppId, Secret);
        using var socket = new FakeSocket(WebSocketState.Open);
        using var stop = new CancellationTokenSource();
        socket.EnqueueText(Encoding.UTF8.GetBytes("partial"), false);
        if (cancel) socket.WaitForCancellationWhenEmpty = true;
        else socket.ReadFailure = new WebSocketException($"{Secret} {Token}");
        int eventEnd = 0, observableEnd = 0, rawCount = 0;
        bot.Events.RawMessageReceived += (_, _) => rawCount++;
        bot.Events.DisconnectionHappened += (_, _) => eventEnd++;
        using var raw = bot.RawMessageReceived.Subscribe(_ => rawCount++);
        using var end = bot.DisconnectionHappened.Subscribe(_ => observableEnd++);

        var listening = bot.ListenAsync(socket, stop.Token);
        if (cancel)
        {
            await socket.WaitingForFrame.Task.WaitAsync(TimeSpan.FromSeconds(5));
            stop.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listening.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        else
        {
            var ex = await Assert.ThrowsAsync<BotGatewayException>(() => listening);
            Assert.DoesNotContain(Secret, ex.ToString());
            Assert.DoesNotContain(Token, ex.ToString());
        }

        Assert.Equal(0, rawCount);
        Assert.Equal(1, eventEnd);
        Assert.Equal(1, observableEnd);
        Assert.Equal(0, socket.ApplicationSends);
    }
}
