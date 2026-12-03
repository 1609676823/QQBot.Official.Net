using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_msg_receive.html">群管理员开启主动消息通知</see>的强类型通知；保留完整网关原文。</summary>
public sealed class GroupMsgReceiveEventArgs : GatewayDispatchEventArgs
{
    internal const string EventType = "GROUP_MSG_RECEIVE";

    /// <summary>创建空模型；给 <see cref="GatewayDispatchEventArgs.realJsonstring"/> 赋值即可解析信封。</summary>
    public GroupMsgReceiveEventArgs() : base(EventType) { }

    /// <summary>类型匹配的事件体；操作码、事件名不符或事件体不是对象时为 null。</summary>
    [JsonPropertyName("d")] public GroupNotificationBody? Data { get; private set; }

    /// <inheritdoc/>
    internal override void ReadBody(JsonObject? body) => Data = body is null ? null : new GroupNotificationBody(body);
}
