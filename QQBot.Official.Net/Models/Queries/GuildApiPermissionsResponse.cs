using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildApiPermissionsResponse : QueryResponse
{
    /// <summary>机器人在本频道的接口权限条目列表；是否已授权由各条目的 auth_status 表示。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("apis")] public IReadOnlyList<GuildApiPermissionItem>? Apis { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Apis = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["apis"] is JsonArray array)
            {
                var items = new List<GuildApiPermissionItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GuildApiPermissionItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Apis = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Apis != null;
    }
}
