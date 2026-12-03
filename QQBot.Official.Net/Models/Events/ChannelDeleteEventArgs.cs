using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_delete.html">删除子频道</see>的强类型通知；保留完整网关原文。</summary>
public sealed class ChannelDeleteEventArgs : GatewayDispatchEventArgs
{
    internal const string EventType = "CHANNEL_DELETE";

    /// <summary>创建空模型；给 <see cref="GatewayDispatchEventArgs.realJsonstring"/> 赋值即可解析信封。</summary>
    public ChannelDeleteEventArgs() : base(EventType) { }

    /// <summary>类型匹配的事件体；操作码、事件名不符或事件体不是对象时为 null。</summary>
    [JsonPropertyName("d")] public ChannelEventBody? Data { get; private set; }

    /// <inheritdoc/>
    internal override void ReadBody(JsonObject? body) => Data = body is null ? null : new ChannelEventBody(body);
}
