using QQBot.Official.Net.Models.Events;

namespace QQBot.Official.Net;

/// <summary>网关通知入口。每种通知只有一个来源，可用 .NET 事件或不重放的可观察序列订阅。</summary>
/// <remarks>订阅者在产生通知的收发任务中同步执行，应尽快返回。收发回调可并行，单个回调异常不阻断其他订阅者。</remarks>
public sealed class GatewayEvents
{
    /// <summary>创建属于一个客户端的通知入口，所有通道起初均无订阅者。</summary>
    internal GatewayEvents() { }

    private readonly EventStream<RawMessageEventArgs> received = new();

    /// <summary>收到一条完整文本时触发；不会发布片段或关闭帧。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public event EventHandler<RawMessageEventArgs>? RawMessageReceived
    {
        add => received.Handlers += value;
        remove => received.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="RawMessageReceived"/> 相同的完整下行原文，不重放历史报文。</summary>
    public IObservable<RawMessageEventArgs> ReceivedStream => received;

    /// <summary>一次发布，将同一份下行通知交给事件处理器和序列订阅者。</summary>
    /// <param name="sender">收到文本的客户端。</param>
    /// <param name="text">重组、解码后的完整原文。</param>
    internal void PublishReceived(BotClient sender, string text) =>
        received.Publish(sender, new RawMessageEventArgs(text));

    private readonly EventStream<ReadyEventArgs> ready = new();

    /// <summary>本次托管连接首次确认<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY</see>并启动心跳后触发；不是 WebSocket 握手通知。</summary>
    public event EventHandler<ReadyEventArgs>? Ready
    {
        add => ready.Handlers += value;
        remove => ready.Handlers -= value;
    }

    /// <summary>与 <see cref="Ready"/> 共享同一份就绪通知，不重放已确认的会话。</summary>
    public IObservable<ReadyEventArgs> ReadyStream => ready;

    /// <summary>将首次确认的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY</see> 交给本客户端的订阅者。</summary>
    /// <param name="sender">已确认该会话的客户端。</param>
    /// <param name="args">本次确认使用的完整 READY 模型。</param>
    internal void PublishReady(BotClient sender, ReadyEventArgs args) => ready.Publish(sender, args);

    private readonly EventStream<GroupAtMessageEventArgs> groupAtMessages = new();

    /// <summary>托管连接收到一条带有效正文的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人消息</see>时触发，原文通知不变。</summary>
    public event EventHandler<GroupAtMessageEventArgs>? GroupAtMessageReceived
    {
        add => groupAtMessages.Handlers += value;
        remove => groupAtMessages.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupAtMessageReceived"/> 相同的群 @ 文本通知，不重放历史消息。</summary>
    public IObservable<GroupAtMessageEventArgs> GroupAtMessageStream => groupAtMessages;

    private readonly EventStream<C2CMessageEventArgs> c2cMessages = new();

    /// <summary>托管连接收到有正文的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html">QQ 单聊消息</see>时触发，不发送回复。</summary>
    public event EventHandler<C2CMessageEventArgs>? C2CMessageReceived
    {
        add => c2cMessages.Handlers += value;
        remove => c2cMessages.Handlers -= value;
    }

    /// <summary>与 <see cref="C2CMessageReceived"/> 共享同一份参数，不重放历史。</summary>
    public IObservable<C2CMessageEventArgs> C2CMessageStream => c2cMessages;

    private readonly EventStream<ChannelAtMessageEventArgs> channelAtMessages = new();

    /// <summary>托管连接收到有正文的<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html#at-message-create-intents-public-guild-messages">文字子频道 @ 机器人消息</see>时触发，不发送回复。</summary>
    public event EventHandler<ChannelAtMessageEventArgs>? ChannelAtMessageReceived
    {
        add => channelAtMessages.Handlers += value;
        remove => channelAtMessages.Handlers -= value;
    }

    /// <summary>与 <see cref="ChannelAtMessageReceived"/> 共享同一份参数，不重放历史。</summary>
    public IObservable<ChannelAtMessageEventArgs> ChannelAtMessageStream => channelAtMessages;

    private readonly EventStream<DirectMessageEventArgs> directMessages = new();

    /// <summary>托管连接收到有正文的<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html#direct-message-create-intents-direct-message">频道私信消息</see>时触发，不发送回复。</summary>
    public event EventHandler<DirectMessageEventArgs>? DirectMessageReceived
    {
        add => directMessages.Handlers += value;
        remove => directMessages.Handlers -= value;
    }

    /// <summary>与 <see cref="DirectMessageReceived"/> 共享同一份参数，不重放历史。</summary>
    public IObservable<DirectMessageEventArgs> DirectMessageStream => directMessages;

    private readonly EventStream<GroupMessageEventArgs> groupMessage = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群全量消息</see>时触发。</summary>
    public event EventHandler<GroupMessageEventArgs>? GroupMessageReceived
    {
        add => groupMessage.Handlers += value;
        remove => groupMessage.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupMessageReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupMessageEventArgs> GroupMessageStream => groupMessage;

    private readonly EventStream<FriendAddEventArgs> friendAdd = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_add.html">用户添加机器人好友</see>时触发。</summary>
    public event EventHandler<FriendAddEventArgs>? FriendAddReceived
    {
        add => friendAdd.Handlers += value;
        remove => friendAdd.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="FriendAddReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<FriendAddEventArgs> FriendAddStream => friendAdd;

    private readonly EventStream<FriendDelEventArgs> friendDel = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_del.html">用户删除机器人好友</see>时触发。</summary>
    public event EventHandler<FriendDelEventArgs>? FriendDelReceived
    {
        add => friendDel.Handlers += value;
        remove => friendDel.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="FriendDelReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<FriendDelEventArgs> FriendDelStream => friendDel;

    private readonly EventStream<C2CMsgReceiveEventArgs> c2cMsgReceive = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_msg_receive.html">用户开启单聊主动消息</see>时触发。</summary>
    public event EventHandler<C2CMsgReceiveEventArgs>? C2CMsgReceiveReceived
    {
        add => c2cMsgReceive.Handlers += value;
        remove => c2cMsgReceive.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="C2CMsgReceiveReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<C2CMsgReceiveEventArgs> C2CMsgReceiveStream => c2cMsgReceive;

    private readonly EventStream<C2CMsgRejectEventArgs> c2cMsgReject = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_msg_reject.html">用户关闭单聊主动消息</see>时触发。</summary>
    public event EventHandler<C2CMsgRejectEventArgs>? C2CMsgRejectReceived
    {
        add => c2cMsgReject.Handlers += value;
        remove => c2cMsgReject.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="C2CMsgRejectReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<C2CMsgRejectEventArgs> C2CMsgRejectStream => c2cMsgReject;

    private readonly EventStream<GroupAddRobotEventArgs> groupAddRobot = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_add_robot.html">机器人加入群聊</see>时触发。</summary>
    public event EventHandler<GroupAddRobotEventArgs>? GroupAddRobotReceived
    {
        add => groupAddRobot.Handlers += value;
        remove => groupAddRobot.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupAddRobotReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupAddRobotEventArgs> GroupAddRobotStream => groupAddRobot;

    private readonly EventStream<GroupDelRobotEventArgs> groupDelRobot = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_del_robot.html">机器人退出群聊</see>时触发。</summary>
    public event EventHandler<GroupDelRobotEventArgs>? GroupDelRobotReceived
    {
        add => groupDelRobot.Handlers += value;
        remove => groupDelRobot.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupDelRobotReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupDelRobotEventArgs> GroupDelRobotStream => groupDelRobot;

    private readonly EventStream<GroupMsgReceiveEventArgs> groupMsgReceive = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_msg_receive.html">群管理员开启主动消息通知</see>时触发。</summary>
    public event EventHandler<GroupMsgReceiveEventArgs>? GroupMsgReceiveReceived
    {
        add => groupMsgReceive.Handlers += value;
        remove => groupMsgReceive.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupMsgReceiveReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupMsgReceiveEventArgs> GroupMsgReceiveStream => groupMsgReceive;

    private readonly EventStream<GroupMsgRejectEventArgs> groupMsgReject = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_msg_reject.html">群管理员关闭主动消息通知</see>时触发。</summary>
    public event EventHandler<GroupMsgRejectEventArgs>? GroupMsgRejectReceived
    {
        add => groupMsgReject.Handlers += value;
        remove => groupMsgReject.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupMsgRejectReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupMsgRejectEventArgs> GroupMsgRejectStream => groupMsgReject;

    private readonly EventStream<GroupMemberAddEventArgs> groupMemberAdd = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_add.html">群成员加入</see>时触发。</summary>
    public event EventHandler<GroupMemberAddEventArgs>? GroupMemberAddReceived
    {
        add => groupMemberAdd.Handlers += value;
        remove => groupMemberAdd.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupMemberAddReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupMemberAddEventArgs> GroupMemberAddStream => groupMemberAdd;

    private readonly EventStream<GroupMemberRemoveEventArgs> groupMemberRemove = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_remove.html">群成员退出或被移除</see>时触发。</summary>
    public event EventHandler<GroupMemberRemoveEventArgs>? GroupMemberRemoveReceived
    {
        add => groupMemberRemove.Handlers += value;
        remove => groupMemberRemove.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupMemberRemoveReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupMemberRemoveEventArgs> GroupMemberRemoveStream => groupMemberRemove;

    private readonly EventStream<GroupJoinRequestEventArgs> groupJoinRequest = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">用户申请入群</see>时触发。</summary>
    public event EventHandler<GroupJoinRequestEventArgs>? GroupJoinRequestReceived
    {
        add => groupJoinRequest.Handlers += value;
        remove => groupJoinRequest.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GroupJoinRequestReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GroupJoinRequestEventArgs> GroupJoinRequestStream => groupJoinRequest;

    private readonly EventStream<GuildCreateEventArgs> guildCreate = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_create.html">机器人加入频道</see>时触发。</summary>
    public event EventHandler<GuildCreateEventArgs>? GuildCreateReceived
    {
        add => guildCreate.Handlers += value;
        remove => guildCreate.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GuildCreateReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GuildCreateEventArgs> GuildCreateStream => guildCreate;

    private readonly EventStream<GuildUpdateEventArgs> guildUpdate = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_update.html">频道资料更新</see>时触发。</summary>
    public event EventHandler<GuildUpdateEventArgs>? GuildUpdateReceived
    {
        add => guildUpdate.Handlers += value;
        remove => guildUpdate.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GuildUpdateReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GuildUpdateEventArgs> GuildUpdateStream => guildUpdate;

    private readonly EventStream<GuildDeleteEventArgs> guildDelete = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_delete.html">机器人退出频道</see>时触发。</summary>
    public event EventHandler<GuildDeleteEventArgs>? GuildDeleteReceived
    {
        add => guildDelete.Handlers += value;
        remove => guildDelete.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="GuildDeleteReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<GuildDeleteEventArgs> GuildDeleteStream => guildDelete;

    private readonly EventStream<ChannelCreateEventArgs> channelCreate = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_create.html">创建子频道</see>时触发。</summary>
    public event EventHandler<ChannelCreateEventArgs>? ChannelCreateReceived
    {
        add => channelCreate.Handlers += value;
        remove => channelCreate.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="ChannelCreateReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<ChannelCreateEventArgs> ChannelCreateStream => channelCreate;

    private readonly EventStream<ChannelUpdateEventArgs> channelUpdate = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_update.html">更新子频道</see>时触发。</summary>
    public event EventHandler<ChannelUpdateEventArgs>? ChannelUpdateReceived
    {
        add => channelUpdate.Handlers += value;
        remove => channelUpdate.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="ChannelUpdateReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<ChannelUpdateEventArgs> ChannelUpdateStream => channelUpdate;

    private readonly EventStream<ChannelDeleteEventArgs> channelDelete = new();

    /// <summary>托管连接收到<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_delete.html">删除子频道</see>时触发。</summary>
    public event EventHandler<ChannelDeleteEventArgs>? ChannelDeleteReceived
    {
        add => channelDelete.Handlers += value;
        remove => channelDelete.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="ChannelDeleteReceived"/> 同一次发布的参数，不重放历史。</summary>
    public IObservable<ChannelDeleteEventArgs> ChannelDeleteStream => channelDelete;

    /// <summary>选择本类型的通知源；事件、观察序列和入站视图收到同一对象。</summary>
    /// <param name="sender">收到这条文本的客户端。</param>
    /// <param name="message">本次下行原文对应的已识别业务模型。</param>
    internal void PublishDispatch(BotClient sender, GatewayDispatchEventArgs message)
    {
        switch (message)
        {
            case C2CMessageEventArgs c2c: c2cMessages.Publish(sender, c2c); break;
            case GroupAtMessageEventArgs group: groupAtMessages.Publish(sender, group); break;
            case ChannelAtMessageEventArgs channel: channelAtMessages.Publish(sender, channel); break;
            case DirectMessageEventArgs direct: directMessages.Publish(sender, direct); break;
            case GroupMessageEventArgs value: groupMessage.Publish(sender, value); break;
            case FriendAddEventArgs value: friendAdd.Publish(sender, value); break;
            case FriendDelEventArgs value: friendDel.Publish(sender, value); break;
            case C2CMsgReceiveEventArgs value: c2cMsgReceive.Publish(sender, value); break;
            case C2CMsgRejectEventArgs value: c2cMsgReject.Publish(sender, value); break;
            case GroupAddRobotEventArgs value: groupAddRobot.Publish(sender, value); break;
            case GroupDelRobotEventArgs value: groupDelRobot.Publish(sender, value); break;
            case GroupMsgReceiveEventArgs value: groupMsgReceive.Publish(sender, value); break;
            case GroupMsgRejectEventArgs value: groupMsgReject.Publish(sender, value); break;
            case GroupMemberAddEventArgs value: groupMemberAdd.Publish(sender, value); break;
            case GroupMemberRemoveEventArgs value: groupMemberRemove.Publish(sender, value); break;
            case GroupJoinRequestEventArgs value: groupJoinRequest.Publish(sender, value); break;
            case GuildCreateEventArgs value: guildCreate.Publish(sender, value); break;
            case GuildUpdateEventArgs value: guildUpdate.Publish(sender, value); break;
            case GuildDeleteEventArgs value: guildDelete.Publish(sender, value); break;
            case ChannelCreateEventArgs value: channelCreate.Publish(sender, value); break;
            case ChannelUpdateEventArgs value: channelUpdate.Publish(sender, value); break;
            case ChannelDeleteEventArgs value: channelDelete.Publish(sender, value); break;
        }
    }

    private readonly EventStream<RawMessageSentEventArgs> sent = new();

    /// <summary>成功写入一条完整出站文本后触发；不会发布令牌、失败的写入或关闭控制帧。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public event EventHandler<RawMessageSentEventArgs>? RawMessageSent
    {
        add => sent.Handlers += value;
        remove => sent.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="RawMessageSent"/> 相同的成功发送通知，鉴权令牌已脱敏。</summary>
    public IObservable<RawMessageSentEventArgs> SentStream => sent;

    /// <summary>将同一份已脱敏的出站通知交给两种订阅者。</summary>
    /// <param name="sender">成功写入文本的客户端。</param>
    /// <param name="safeText">成功写入后的诊断文本；Identify 令牌已由发送方脱敏。</param>
    internal void PublishSent(BotClient sender, string safeText) =>
        sent.Publish(sender, new RawMessageSentEventArgs(safeText));

    private readonly EventStream<DisconnectionEventArgs> disconnected = new();

    /// <summary>接收循环退出时触发一次，包括对端关闭、本地取消和接收故障。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public event EventHandler<DisconnectionEventArgs>? DisconnectionHappened
    {
        add => disconnected.Handlers += value;
        remove => disconnected.Handlers -= value;
    }

    /// <summary>订阅与 <see cref="DisconnectionHappened"/> 相同的断开通知；断开不会移除订阅。</summary>
    public IObservable<DisconnectionEventArgs> DisconnectedStream => disconnected;

    /// <summary>将这次断开的通知交给两种订阅者。</summary>
    /// <param name="sender">结束接收的客户端。</param>
    /// <param name="disconnection">本次监听的关闭帧及已脱敏的诊断。</param>
    internal void PublishDisconnected(BotClient sender, DisconnectionEventArgs disconnection) =>
        disconnected.Publish(sender, disconnection);

    /// <summary>一种通知的订阅名单。事件直接注册处理器，序列为每个观察者注册一个处理器。</summary>
    /// <typeparam name="T">该通知的参数类型。</typeparam>
    private sealed class EventStream<T> : IObservable<T> where T : EventArgs
    {
        /// <summary>该通知共用的事件，包含直接注册的处理器和观察者的适配处理器。</summary>
        internal event EventHandler<T>? Handlers;

        /// <summary>从此刻开始接收通知；一份注册只对应一份退订句柄。</summary>
        /// <param name="observer">接收通知的观察者。</param>
        /// <returns>仅移除这次注册的句柄。</returns>
        /// <exception cref="ArgumentNullException">观察者为 null。</exception>
        public IDisposable Subscribe(IObserver<T> observer)
        {
            if (observer is null) throw new ArgumentNullException(nameof(observer));
            EventHandler<T> handler = (_, args) => observer.OnNext(args);
            Handlers += handler;
            return new Subscription(() => Handlers -= handler);
        }

        /// <summary>按注册顺序分发同一份通知；隔离单个订阅者的异常。</summary>
        /// <param name="sender">产生通知的客户端。</param>
        /// <param name="args">交给所有订阅者的同一个通知对象。</param>
        internal void Publish(BotClient sender, T args)
        {
            var handlers = Handlers;
            if (handlers is null) return;
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                try { handler(sender, args); }
                catch (Exception) { /* 应用回调异常不是网关故障；继续通知下一位订阅者。 */ }
            }
        }
    }

    /// <summary>持有一次退订操作；允许多次释放，但只移除一次注册。</summary>
    /// <param name="unsubscribe">解除对应处理器绑定的操作。</param>
    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? remaining = unsubscribe;
        /// <summary>原子取出并执行退订操作；再次释放不产生影响。</summary>
        public void Dispose() => Interlocked.Exchange(ref remaining, null)?.Invoke();
    }
}
