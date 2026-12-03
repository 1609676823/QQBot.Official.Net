using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">QQ 群 @ 机器人消息</see>的接收模型，包含完整网关原文、信封以及可读的事件体字段。</summary>
/// <remarks>托管接收时事件和观察者共享本对象。不要在回调中重新赋值原文；原文可能含用户信息或鉴权扩展，不要写入日志。</remarks>
public sealed class GroupAtMessageEventArgs : GatewayTextMessageEventArgs
{
    internal const string EventType = "GROUP_AT_MESSAGE_CREATE";

    /// <summary>创建空接收模型；给 <see cref="GatewayDispatchEventArgs.realJsonstring"/> 赋值即可解析一条完整信封。</summary>
    public GroupAtMessageEventArgs() : base(EventType) { }

    /// <summary>群 @ 事件体；操作码或事件名不匹配、缺失或不是对象时为 null。</summary>
    [JsonPropertyName("d")] public GroupAtMessageBody? Data { get; private set; }

    /// <summary>消息 ID：取 d.id，不取顶层事件 ID。</summary>
    [JsonIgnore] public string? Id => Data?.Id;

    /// <summary>群 OpenID：取 d.group_openid。</summary>
    [JsonIgnore] public string? GroupOpenId => Data?.GroupOpenId;

    /// <summary>发送者的成员 OpenID：仅取 d.author.member_openid。</summary>
    [JsonIgnore] public string? MemberOpenId => Author?.MemberOpenId;

    /// <summary>d.content 的原样正文；网关分发时仅非空白文本产生业务通知。</summary>
    [JsonIgnore] public override string? Content => Data?.Content;

    /// <summary>d.author 对象；缺失时为 null。</summary>
    [JsonIgnore] public GroupAtMessageAuthor? Author => Data?.Author;

    /// <summary>d.timestamp 的可选 RFC3339 时间字符串。</summary>
    [JsonIgnore] public string? Timestamp => Data?.Timestamp;

    /// <summary>d.message_type 的可选整数内容类型。</summary>
    [JsonIgnore] public long? MessageType => Data?.MessageType;

    /// <summary>d.union_group_openid 的可选跨应用群标识。</summary>
    [JsonIgnore] public string? UnionGroupOpenId => Data?.UnionGroupOpenId;

    /// <summary>消息 ID 的兼容入口，等价于 <see cref="Id"/>；缺失时为 null。</summary>
    [JsonIgnore] public string? id => Id;

    /// <summary>群 OpenID 的兼容入口，等价于 <see cref="GroupOpenId"/>；缺失时为 null。</summary>
    [JsonIgnore] public string? group_openid => GroupOpenId;

    /// <summary>发送者群成员 OpenID 的兼容入口，等价于 <see cref="MemberOpenId"/>；缺失时为 null。</summary>
    [JsonIgnore] public string? member_openid => MemberOpenId;

    /// <summary>正文的兼容入口，等价于 <see cref="Content"/>。</summary>
    [JsonIgnore] public string? content => Content;

    /// <inheritdoc/>
    internal override void ReadBody(JsonObject? body) => Data = body is null ? null : new GroupAtMessageBody(body);
}
