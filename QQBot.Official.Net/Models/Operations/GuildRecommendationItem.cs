using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">一项推荐子频道</see>。</summary>
public sealed class GuildRecommendationItem
{
    /// <summary>推荐的子频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; }

    /// <summary>推荐语；缺失或错型时为 null。</summary>
    [JsonPropertyName("introduce")] public string? Introduce { get; }

    /// <summary>按各自类型读取当前的嵌套对象。坏字段不影响同级字段。</summary>
    /// <param name="fields">当前业务响应的子对象。</param>
    internal GuildRecommendationItem(JsonObject fields)
    {
        try
        {
            if (fields["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["introduce"] is JsonValue field && field.TryGetValue<string>(out var value))
                Introduce = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
    }
}
