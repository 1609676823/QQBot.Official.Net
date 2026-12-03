using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id.get.html">获取频道详情</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildResponse : QueryResponse
{
    /// <summary>频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>频道名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>频道头像 URL。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("icon")] public string? Icon { get; private set; }

    /// <summary>创建者用户 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("owner_id")] public string? OwnerId { get; private set; }

    /// <summary>当前机器人是否为创建者。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("owner")] public bool? Owner { get; private set; }

    /// <summary>成员数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("member_count")] public long? MemberCount { get; private set; }

    /// <summary>最大成员数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("max_members")] public long? MaxMembers { get; private set; }

    /// <summary>频道描述。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("description")] public string? Description { get; private set; }

    /// <summary>加入时间，ISO8601 格式。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Id = null;
        Name = null;
        Icon = null;
        OwnerId = null;
        Owner = null;
        MemberCount = null;
        MaxMembers = null;
        Description = null;
        JoinedAt = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["icon"] is JsonValue field && field.TryGetValue<string>(out var value))
                Icon = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["owner_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                OwnerId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["owner"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Owner = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["member_count"] is JsonValue field && field.TryGetValue<long>(out var value))
                MemberCount = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["max_members"] is JsonValue field && field.TryGetValue<long>(out var value))
                MaxMembers = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["description"] is JsonValue field && field.TryGetValue<string>(out var value))
                Description = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(Id);
    }
}
