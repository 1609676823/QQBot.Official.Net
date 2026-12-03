using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道</see>和<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信</see>共用的 Message 回执。映射普通文本所需的字段，其他信息保留在原文中。</summary>
public sealed class ChannelTextReplyResponse : TextReplyResponse
{
    /// <summary>发送到的子频道 ID，缺失或不是字符串时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }
    /// <summary>回执中的频道或私信会话 ID，缺失或不是字符串时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }
    /// <summary>消息正文，不修剪；缺失或不是字符串时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; private set; }

    /// <inheritdoc/>
    internal override void ReadReplyFields(JsonObject? fields)
    {
        ChannelId = GuildId = Content = null;
        try
        {
            if (fields?["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }
        try
        {
            if (fields?["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }
        try
        {
            if (fields?["content"] is JsonValue field && field.TryGetValue<string>(out var value))
                Content = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }
    }
}
