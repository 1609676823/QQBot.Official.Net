using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>一条托管网关<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html#direct-message-create-intents-direct-message">频道私信消息</see>的完整原文及已识别字段。</summary>
public sealed class DirectMessageEventArgs : GatewayTextMessageEventArgs
{
    internal const string EventType = "DIRECT_MESSAGE_CREATE";

    /// <summary>创建空模型；可给 <see cref="GatewayDispatchEventArgs.realJsonstring"/> 赋值解析完整报文。</summary>
    public DirectMessageEventArgs() : base(EventType) { }

    /// <summary>类型匹配的事件体 d；缺失或错型时为 null。</summary>
    [JsonPropertyName("d")] public ChannelMessageBody? Data { get; private set; }

    /// <summary>被动回复引用的消息 ID，取 d.id 而不是顶层事件 ID。</summary>
    [JsonIgnore] public string? Id => Data?.Id;

    /// <inheritdoc/>
    [JsonIgnore] public override string? Content => Data?.Content;

    /// <summary>发送者 ID，取 d.author.id。</summary>
    [JsonIgnore] public string? AuthorId => Data?.Author?.Id;

    /// <summary>此条消息的 d.channel_id，不用于私信回复。</summary>
    [JsonIgnore] public string? ChannelId => Data?.ChannelId;

    /// <summary>私信会话 ID，取 d.guild_id；不使用来源频道 ID。</summary>
    [JsonIgnore] public string? GuildId => Data?.GuildId;

    /// <inheritdoc/>
    internal override void ReadBody(JsonObject? body) => Data = body is null ? null : new ChannelMessageBody(body);
}
