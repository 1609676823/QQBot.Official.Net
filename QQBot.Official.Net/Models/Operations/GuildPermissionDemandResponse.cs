using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">频道接口授权申请回执</see>。</summary>
public sealed class GuildPermissionDemandResponse : OperationResponse
{
    /// <summary>频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>投送子频道 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }

    /// <summary>接口权限标识；缺失或错型时为 null。</summary>
    [JsonPropertyName("api_identify")] public GuildPermissionDemandIdentity? ApiIdentify { get; private set; }

    /// <summary>授权链接标题；缺失或错型时为 null。</summary>
    [JsonPropertyName("title")] public string? Title { get; private set; }

    /// <summary>用途说明；缺失或错型时为 null。</summary>
    [JsonPropertyName("desc")] public string? Desc { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GuildId = null;
        ChannelId = null;
        ApiIdentify = null;
        Title = null;
        Desc = null;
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
            if (fields["api_identify"] is JsonObject child) ApiIdentify = new GuildPermissionDemandIdentity(child);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["title"] is JsonValue field && field.TryGetValue<string>(out var value))
                Title = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["desc"] is JsonValue field && field.TryGetValue<string>(out var value))
                Desc = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(GuildId) && !string.IsNullOrWhiteSpace(ChannelId) && !string.IsNullOrWhiteSpace(ApiIdentify?.Method) && !string.IsNullOrWhiteSpace(ApiIdentify?.Path);
    }
}
