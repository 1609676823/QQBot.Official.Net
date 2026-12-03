using QQBot.Official.Net.Models.Events;

namespace QQBot.Official.Net;

/// <summary>同一客户端的入站消息视图。先收到完整原文；托管连接首次确认 READY 或识别出业务事件时，再收到对应的强类型参数。</summary>
/// <remarks>与 <see cref="GatewayEvents.ReceivedStream"/>、<see cref="GatewayEvents.ReadyStream"/> 及各业务事件流共用来源和参数，不重放历史，不包含出站或断开通知。</remarks>
public sealed class ReceivedMessageStream : IObservable<EventArgs>
{
    private readonly IObservable<EventArgs>[] sources;

    /// <summary>选取本客户端已有的入站通知源；创建视图时不注册任何观察者。</summary>
    /// <param name="events">客户端自己的网关通知入口。</param>
    internal ReceivedMessageStream(GatewayEvents events) =>
        sources = [events.ReceivedStream, events.ReadyStream, events.C2CMessageStream, events.GroupAtMessageStream,
            events.ChannelAtMessageStream, events.DirectMessageStream,
            events.GroupMessageStream, events.FriendAddStream, events.FriendDelStream,
            events.C2CMsgReceiveStream, events.C2CMsgRejectStream, events.GroupAddRobotStream,
            events.GroupDelRobotStream, events.GroupMsgReceiveStream, events.GroupMsgRejectStream,
            events.GroupMemberAddStream, events.GroupMemberRemoveStream, events.GroupJoinRequestStream,
            events.GuildCreateStream, events.GuildUpdateStream, events.GuildDeleteStream,
            events.ChannelCreateStream, events.ChannelUpdateStream, events.ChannelDeleteStream];

    /// <summary>只接收可赋给指定类型的入站参数，不改变网关订阅权限或启动状态。</summary>
    /// <typeparam name="T">要接收的参数类型，例如 <see cref="GroupAtMessageEventArgs"/>。选择 <see cref="EventArgs"/> 可接收全部入站通知。</typeparam>
    /// <returns>与原事件共享参数的热流；不匹配任何入站类型时不会产生通知。</returns>
    public IObservable<T> OfType<T>() where T : EventArgs => new TypedMessages<T>(sources);

    /// <summary>接收完整入站原文、确认的 READY 及可识别的业务消息；不会补发订阅前的通知。</summary>
    /// <param name="observer">接收入站参数的观察者。</param>
    /// <returns>只取消本次订阅的句柄，不影响连接或其他订阅者。</returns>
    /// <exception cref="ArgumentNullException">观察者为 null。</exception>
    public IDisposable Subscribe(IObserver<EventArgs> observer) => OfType<EventArgs>().Subscribe(observer);

    /// <summary>只从参数类型匹配的源订阅。每个源仅发布一种密封类型，协变判断等价于逐条检查参数类型。</summary>
    /// <typeparam name="T">调用方选取的入站参数类型。</typeparam>
    /// <param name="sources">同一客户端提供的所有入站类型源。</param>
    private sealed class TypedMessages<T>(IObservable<EventArgs>[] sources) : IObservable<T> where T : EventArgs
    {
        /// <summary>只注册到该观察者可接收的源；不同订阅各自持有退订句柄。</summary>
        /// <param name="observer">接收原参数对象的观察者。</param>
        /// <returns>取消本次所有匹配注册的句柄，没有匹配项时也可以安全释放。</returns>
        /// <exception cref="ArgumentNullException">观察者为 null。</exception>
        public IDisposable Subscribe(IObserver<T> observer)
        {
            if (observer is null) throw new ArgumentNullException(nameof(observer));
            var subscriptions = sources.OfType<IObservable<T>>().Select(source => source.Subscribe(observer)).ToArray();
            return new MessageSubscriptions(subscriptions);
        }
    }

    /// <summary>一起释放一次入站订阅所取得的全部句柄。</summary>
    /// <param name="subscriptions">仅属于本次订阅的注册，不与其他观察者共享。</param>
    private sealed class MessageSubscriptions(IDisposable[] subscriptions) : IDisposable
    {
        /// <summary>移除本次注册；各源的退订句柄均支持重复释放。</summary>
        public void Dispose()
        {
            foreach (var subscription in subscriptions) subscription.Dispose();
        }
    }
}
