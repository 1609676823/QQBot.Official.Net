using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">创建频道公告的响应</see>。</summary>
public sealed class GuildAnnouncementResponse : OperationResponse
{
    /// <summary>频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>子频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }

    /// <summary>消息型公告的消息 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("message_id")] public string? MessageId { get; private set; }

    /// <summary>公告类型；缺失或错型时为 null。</summary>
    [JsonPropertyName("announces_type")] public long? AnnouncesType { get; private set; }

    /// <summary>推荐子频道列表；缺失或错型时为 null。</summary>
    [JsonPropertyName("recommend_channels")] public IReadOnlyList<GuildRecommendationItem>? RecommendChannels { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GuildId = null;
        ChannelId = null;
        MessageId = null;
        AnnouncesType = null;
        RecommendChannels = null;
        if (root is not JsonObject fields) return false;
        try
        {
            if (fields["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["message_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                MessageId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["announces_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                AnnouncesType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["recommend_channels"] is JsonArray list)
            {
                var items = new List<GuildRecommendationItem>();
                foreach (var item in list)
                {
                    try
                    {
                        if (item is JsonObject node) items.Add(new GuildRecommendationItem(node));
                    }
                    catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
                }
                RecommendChannels = items.AsReadOnly();
            }
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(GuildId) && ((!string.IsNullOrWhiteSpace(MessageId) && !string.IsNullOrWhiteSpace(ChannelId)) || RecommendChannels?.Any(c => !string.IsNullOrWhiteSpace(c.ChannelId)) == true);
    }
}
