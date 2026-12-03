using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>的嵌套数据（BotGuildSummary），与根响应共享一次 JSON 解析。</summary>
public sealed class BotGuildSummary
{
    /// <summary>频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>频道名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>频道头像 URL。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("icon")] public string? Icon { get; private set; }

    /// <summary>频道创建者 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("owner_id")] public string? OwnerId { get; private set; }

    /// <summary>当前机器人是否为该频道的创建者。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("owner")] public bool? Owner { get; private set; }

    /// <summary>机器人加入频道的时间，以 ISO 8601 字符串返回。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <summary>频道成员数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("member_count")] public long? MemberCount { get; private set; }

    /// <summary>频道成员上限。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("max_members")] public long? MaxMembers { get; private set; }

    /// <summary>频道简介。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("description")] public string? Description { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 BotGuildSummary。</returns>
    internal static BotGuildSummary FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new BotGuildSummary();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["icon"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Icon = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["owner_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.OwnerId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["owner"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Owner = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["member_count"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.MemberCount = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["max_members"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.MaxMembers = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["description"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Description = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
