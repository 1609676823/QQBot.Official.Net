using System.Collections.Concurrent;
using System.Text;

namespace QQBot.Official.Net.Tests;

/// <summary>可取消的单次门闩；进入和放行分别由被测传输及测试驱动，不用睡眠推测顺序。</summary>
internal sealed class TestGate
{
    private readonly TaskCompletionSource<bool> entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Entered => entered.Task;

    /// <summary>标记已进入控制点，等待放行或取消。</summary>
    /// <param name="ct">控制本次挂起操作的取消标记。</param>
    /// <returns>放行时完成，或在取消时抛出取消异常的任务。</returns>
    public Task Wait(CancellationToken ct)
    {
        entered.TrySetResult(true);
        return released.Task.WaitAsync(ct);
    }

    /// <summary>放行此门闩；不会推进其他读写或计时。</summary>
    public void Open() => released.TrySetResult(true);
}

/// <summary>捕获每次异步等待的周期，只按测试显式指令推进，另外跟踪仍未退出的等待数。</summary>
internal sealed class ManualHeartbeatClock
{
    private readonly ConcurrentDictionary<int, TestGate> ticks = new();
    private readonly ConcurrentDictionary<int, int> intervals = new();
    private int scheduled, active;
    public int Scheduled => Volatile.Read(ref scheduled);
    public int Active => Volatile.Read(ref active);

    /// <summary>记录 SDK 实际传入的毫秒数；等待单次推进或当前连接取消。</summary>
    /// <param name="ms">SDK 算出的发送周期。</param>
    /// <param name="ct">当前心跳任务的取消标记。</param>
    /// <returns>被手动放行时成功、取消时结束的等待任务。</returns>
    public async Task Delay(int ms, CancellationToken ct)
    {
        var index = Interlocked.Increment(ref scheduled);
        intervals[index] = ms;
        Interlocked.Increment(ref active);
        try { await Tick(index).Wait(ct).ConfigureAwait(false); }
        finally { Interlocked.Decrement(ref active); }
    }

    /// <summary>获取指定编号的控制点，测试可在等待建立前或之后持有它。</summary>
    /// <param name="index">从 1 开始的等待编号。</param>
    /// <returns>仅控制这一次等待的门闩。</returns>
    public TestGate Tick(int index) => ticks.GetOrAdd(index, _ => new TestGate());

    /// <summary>读取已建立等待的实际入参，未建立时不返回猜测值。</summary>
    /// <param name="index">从 1 开始的等待编号。</param>
    /// <returns>SDK 传给等待器的毫秒数。</returns>
    public int Interval(int index) => intervals[index];
}

/// <summary>为<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关协议</see>测试预订阅两套接口，并用假令牌和独立的手动时钟创建客户端。</summary>
internal sealed class HeartbeatFixture : IAsyncDisposable
{
    public readonly GatewayFixture Transport = new();
    public readonly ManualHeartbeatClock Clock = new();
    public readonly BotClient Bot;
    public readonly ConcurrentQueue<string> EventIn = new(), StreamIn = new(), EventOut = new(), StreamOut = new();
    public readonly ConcurrentQueue<string> EventOrder = new(), StreamOrder = new();
    private readonly HttpClient http;
    private readonly IDisposable[] subscriptions;

    /// <summary>分别记录 <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关</see>收发及断开；未传系数时调用使用 SDK 默认值的构造器。</summary>
    /// <param name="ratio">测试指定的实例系数；不传时由 SDK 选用默认系数。</param>
    public HeartbeatFixture(double? ratio = null)
    {
        http = new HttpClient(Transport);
        Bot = ratio.HasValue
            ? new BotClient(GatewayFixture.AppId, GatewayFixture.Secret, http, Transport.Connect, Clock.Delay, ratio.Value)
            : new BotClient(GatewayFixture.AppId, GatewayFixture.Secret, http, Transport.Connect, Clock.Delay);
        Bot.Events.RawMessageReceived += (_, e) => EventIn.Enqueue(e.Text);
        Bot.Events.RawMessageSent += (_, e) => { EventOut.Enqueue(e.Text); EventOrder.Enqueue("sent"); };
        Bot.Events.DisconnectionHappened += (_, _) => EventOrder.Enqueue("end");
        subscriptions =
        [
            Bot.RawMessageReceived.Subscribe(e => StreamIn.Enqueue(e.Text)),
            Bot.RawMessageSent.Subscribe(e => { StreamOut.Enqueue(e.Text); StreamOrder.Enqueue("sent"); }),
            Bot.DisconnectionHappened.Subscribe(_ => StreamOrder.Enqueue("end"))
        ];
    }

    /// <summary>向当前模拟套接字添加一组完整的入站原文，供启动前安排确定性读序列。</summary>
    /// <param name="texts">要按顺序交付的原始报文。</param>
    public void Feed(params string[] texts)
    {
        foreach (var text in texts) Transport.Socket.EnqueueText(Encoding.UTF8.GetBytes(text), true);
    }

    /// <summary>停止客户端后退订序列并释放内存 HTTP 传输。</summary>
    /// <returns>在连接的资源和测试所持传输均得到释放后完成的任务。</returns>
    public async ValueTask DisposeAsync()
    {
        try { await Bot.DisposeAsync(); }
        finally
        {
            foreach (var subscription in subscriptions) subscription.Dispose();
            http.Dispose();
        }
    }
}
