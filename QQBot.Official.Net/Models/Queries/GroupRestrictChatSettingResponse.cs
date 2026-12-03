using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupRestrictChatSettingResponse : QueryResponse
{
    /// <summary>群级禁言规则（全员禁言配置）。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("global_rule")] public GroupMuteRule? GlobalRule { get; private set; }

    /// <summary>当前处于禁言中的用户列表（不含已过期）。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("members")] public IReadOnlyList<GroupMutedMember>? Members { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GlobalRule = null;
        Members = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["global_rule"] is JsonObject child)
                GlobalRule = GroupMuteRule.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["members"] is JsonArray array)
            {
                var items = new List<GroupMutedMember>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupMutedMember.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Members = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return GlobalRule != null && Members != null;
    }
}
