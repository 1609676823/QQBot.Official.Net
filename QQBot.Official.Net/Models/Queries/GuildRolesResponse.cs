using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildRolesResponse : QueryResponse
{
    /// <summary>频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>指定频道中定义的身份组。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("roles")] public IReadOnlyList<GuildRoleItem>? Roles { get; private set; }

    /// <summary>频道的身份组数量上限，按官方响应保留字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("role_num_limit")] public string? RoleNumLimit { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GuildId = null;
        Roles = null;
        RoleNumLimit = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["roles"] is JsonArray array)
            {
                var items = new List<GuildRoleItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GuildRoleItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Roles = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["role_num_limit"] is JsonValue field && field.TryGetValue<string>(out var value))
                RoleNumLimit = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Roles != null;
    }
}
