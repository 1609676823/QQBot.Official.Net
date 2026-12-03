using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_create.html">频道加入、更新和退出事件中的频道信息</see>，逐字段读取。</summary>
public sealed class GuildEventBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GuildEventBody(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["icon"] is JsonValue field && field.TryGetValue<string>(out var value))
                Icon = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["owner_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                OwnerId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["member_count"] is JsonValue field && field.TryGetValue<long>(out var value))
                MemberCount = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["max_members"] is JsonValue field && field.TryGetValue<long>(out var value))
                MaxMembers = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["description"] is JsonValue field && field.TryGetValue<string>(out var value))
                Description = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["op_user_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                OpUserId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>对象 ID，不取网关顶层事件 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>频道名称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; }

    /// <summary>频道图标地址；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("icon")] public string? Icon { get; }

    /// <summary>创建者 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("owner_id")] public string? OwnerId { get; }

    /// <summary>频道成员数；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_count")] public long? MemberCount { get; }

    /// <summary>频道成员上限；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("max_members")] public long? MaxMembers { get; }

    /// <summary>频道简介；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("description")] public string? Description { get; }

    /// <summary>机器人加入时间（ISO8601）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; }

    /// <summary>操作人 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("op_user_id")] public string? OpUserId { get; }
}
