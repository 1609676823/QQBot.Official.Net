using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_batch_remove_members.post.html">群成员批量移除</see>的回执；保留原始 JSON。</summary>
public sealed class GroupMembersRemovedResponse : OperationResponse
{
    /// <summary>本次移除操作的结果。缺失或错型为 null。</summary>
    [JsonPropertyName("remove_members_result")] public string? RemoveMembersResult { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        RemoveMembersResult = null;
        var fields = root as JsonObject;
        try
        {
            if (fields?["remove_members_result"] is JsonValue field && field.TryGetValue<string>(out var value))
                RemoveMembersResult = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return RemoveMembersResult == "success";
    }
}
