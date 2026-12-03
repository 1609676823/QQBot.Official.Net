using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>一条托管网关<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html">QQ 单聊消息</see>的完整原文及已识别字段。</summary>
public sealed class C2CMessageEventArgs : GatewayTextMessageEventArgs
{
    internal const string EventType = "C2C_MESSAGE_CREATE";

    /// <summary>创建空模型；可给 <see cref="GatewayDispatchEventArgs.realJsonstring"/> 赋值解析完整报文。</summary>
    public C2CMessageEventArgs() : base(EventType) { }

    /// <summary>类型匹配的事件体 d；缺失或错型时为 null。</summary>
    [JsonPropertyName("d")] public C2CMessageBody? Data { get; private set; }

    /// <summary>被动回复引用的消息 ID，取 d.id 而不是顶层事件 ID。</summary>
    [JsonIgnore] public string? Id => Data?.Id;

    /// <inheritdoc/>
    [JsonIgnore] public override string? Content => Data?.Content;

    /// <summary>单聊用户 OpenID，取 d.author.user_openid，不从其他标识推测。</summary>
    [JsonIgnore] public string? UserOpenId => Data?.Author?.UserOpenId;

    /// <inheritdoc/>
    internal override void ReadBody(JsonObject? body) => Data = body is null ? null : new C2CMessageBody(body);
}
