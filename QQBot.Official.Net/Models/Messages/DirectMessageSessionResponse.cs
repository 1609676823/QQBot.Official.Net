using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#创建私信会话">创建的频道私信会话</see>；不得在日志中输出原始内容。</summary>
public sealed class DirectMessageSessionResponse : OperationResponse
{
    /// <summary>私信会话关联的频道 ID，不是源频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>私信会话关联的子频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }

    /// <summary>创建时间戳（字符串）；缺失或错型时为 null。</summary>
    [JsonPropertyName("create_time")] public string? CreateTime { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GuildId = null;
        ChannelId = null;
        CreateTime = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["create_time"] is JsonValue field && field.TryGetValue<string>(out var value))
                CreateTime = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(GuildId) && !string.IsNullOrWhiteSpace(ChannelId);
    }
}
