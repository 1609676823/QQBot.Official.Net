using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildMembersResponse : QueryResponse
{
    /// <summary>本页返回的频道成员；继续翻页时使用最后一位成员的 user.id 作为 after。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("members")] public IReadOnlyList<GuildMemberItem>? Members { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Members = null;

        try
        {
            if ((root as JsonArray ?? (root as JsonObject)?["members"] as JsonArray) is { } array)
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
                Members = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Members != null;
    }
}
