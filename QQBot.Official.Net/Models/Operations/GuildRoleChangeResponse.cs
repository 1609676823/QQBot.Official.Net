using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html">频道身份组变更的共同结果</see>。</summary>
public abstract class GuildRoleChangeResponse : OperationResponse
{
    /// <summary>频道 ID（更新时返回）；缺失或错型时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>身份组 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("role_id")] public string? RoleId { get; private set; }

    /// <summary>变更后的身份组；缺失或错型时为 null。</summary>
    [JsonPropertyName("role")] public GuildRoleItem? Role { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GuildId = null;
        RoleId = null;
        Role = null;
        if (root is not JsonObject fields) return false;
        try
        {
            if (fields["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["role_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                RoleId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["role"] is JsonObject child) Role = GuildRoleItem.FromFields(child);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(RoleId) && Role?.Id == RoleId;
    }
}
