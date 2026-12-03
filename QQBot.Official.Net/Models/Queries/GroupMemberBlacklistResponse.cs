using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupMemberBlacklistResponse : QueryResponse
{
    /// <summary>黑名单用户列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("users")] public IReadOnlyList<GroupBlacklistMember>? Users { get; private set; }

    /// <summary>下一页游标，空串表示已到末页。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next_cursor")] public string? NextCursor { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Users = null;
        NextCursor = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["users"] is JsonArray array)
            {
                var items = new List<GroupBlacklistMember>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupBlacklistMember.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Users = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["next_cursor"] is JsonValue field && field.TryGetValue<string>(out var value))
                NextCursor = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Users != null;
    }
}
