using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members.get.html">获取群成员列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupMembersResponse : QueryResponse
{
    /// <summary>成员列表，每次最多返回 30 条。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("members")] public IReadOnlyList<GroupMemberSummary>? Members { get; private set; }

    /// <summary>下一页游标，空串表示已到末页。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next_cursor")] public string? NextCursor { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Members = null;
        NextCursor = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["members"] is JsonArray array)
            {
                var items = new List<GroupMemberSummary>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupMemberSummary.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Members = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["next_cursor"] is JsonValue field && field.TryGetValue<string>(out var value))
                NextCursor = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Members != null;
    }
}
