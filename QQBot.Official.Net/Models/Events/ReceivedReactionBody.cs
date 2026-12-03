using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/reaction/model.html">频道表情表态的事件体；不是新消息正文</see>。</summary>
public sealed class ReceivedReactionBody
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedReactionBody(JsonObject node)
    {
        try
        {
            if (node["user_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                UserId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["target"] is JsonObject entry) Target = new ReactionTarget(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["emoji"] is JsonObject entry) Emoji = new ReactionEmoji(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>操作用户 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("user_id")] public string? UserId { get; }

    /// <summary>子频道 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; }

    /// <summary>频道 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; }

    /// <summary>被表态对象；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("target")] public ReactionTarget? Target { get; }

    /// <summary>表情；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("emoji")] public ReactionEmoji? Emoji { get; }
}
