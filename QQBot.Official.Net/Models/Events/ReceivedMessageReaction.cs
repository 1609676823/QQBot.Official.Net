using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html">频道表情表态事件</see>，表达某用户对目标添加或取消表态，不是新收到的一条内容消息。</summary>
public sealed class ReceivedMessageReaction : ReceivedGatewayEnvelope
{
    /// <summary>创建空的表态模型；之后可直接赋值原文。</summary>
    public ReceivedMessageReaction() { }

    /// <summary>表态的用户、目标和表情；不是 ADD/REMOVE 时为空。</summary>
    [JsonPropertyName("d")] public ReceivedReactionBody? Data { get; private set; }
    /// <summary>true 表示添加表态；false 表示移除；未识别表态时为 null。</summary>
    [JsonIgnore] public bool? IsAdded => Data is null ? null : T == "MESSAGE_REACTION_ADD";

    /// <summary>显式识别<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html">MESSAGE_REACTION_ADD/REMOVE</see>，不改变订阅位或触发任何 HTTP 操作。</summary>
    /// <param name="json">本条网关完整原文。</param>
    /// <returns>识别到的表态；其余内容（包括普通来信）返回 null。</returns>
    public static ReceivedMessageReaction? Parse(string? json)
    {
        var reaction = new ReceivedMessageReaction { realJsonstring = json };
        return reaction.Data is null ? null : reaction;
    }

    /// <inheritdoc/>
    internal override void ReadBody(string? eventType, JsonObject? body) =>
        Data = body is not null && eventType is "MESSAGE_REACTION_ADD" or "MESSAGE_REACTION_REMOVE"
            ? new ReceivedReactionBody(body) : null;
}
