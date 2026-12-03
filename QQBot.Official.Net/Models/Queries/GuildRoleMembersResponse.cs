using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_role_members.html">获取频道身份组成员列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildRoleMembersResponse : QueryResponse
{
    /// <summary>当前页属于所查身份组的频道成员。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("data")] public IReadOnlyList<GuildMemberItem>? Data { get; private set; }

    /// <summary>平台给出的后续分页标识，续页时原样用于 start_index，不按本页条数推算。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next")] public string? Next { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Data = null;
        Next = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["data"] is JsonArray array)
            {
                var items = new List<GuildMemberItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GuildMemberItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Data = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["next"] is JsonValue field && field.TryGetValue<string>(out var value))
                Next = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Data != null;
    }
}
