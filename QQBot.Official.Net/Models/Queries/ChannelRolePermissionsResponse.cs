using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_roles_permissions.html">获取子频道身份组权限</see>的响应。完整正文由基类保留。</summary>
public sealed class ChannelRolePermissionsResponse : QueryResponse
{
    /// <summary>返回的权限所属的子频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }

    /// <summary>被查询的频道身份组 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("role_id")] public string? RoleId { get; private set; }

    /// <summary>该身份组的子频道权限位图，以十进制字符串返回；“0”是有效值。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("permissions")] public string? Permissions { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        ChannelId = null;
        RoleId = null;
        Permissions = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["role_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                RoleId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["permissions"] is JsonValue field && field.TryGetValue<string>(out var value))
                Permissions = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(Permissions);
    }
}
