using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html">获取群基本信息</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupInfoResponse : QueryResponse
{
    /// <summary>返回该项资料的 QQ 群 OpenID，不是真实群号。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; private set; }

    /// <summary>群名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("group_name")] public string? GroupName { get; private set; }

    /// <summary>群简介。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("group_finger_memo")] public string? GroupFingerMemo { get; private set; }

    /// <summary>群分类。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("group_class_text")] public string? GroupClassText { get; private set; }

    /// <summary>群标签列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("group_tags")] public IReadOnlyList<string>? GroupTags { get; private set; }

    /// <summary>群成员人数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("group_member_num")] public long? GroupMemberNum { get; private set; }

    /// <summary>跨应用关联群openid，当绑定了3方应用时有效。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_group_openid")] public string? UnionGroupOpenId { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        GroupOpenId = null;
        GroupName = null;
        GroupFingerMemo = null;
        GroupClassText = null;
        GroupTags = null;
        GroupMemberNum = null;
        UnionGroupOpenId = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_name"] is JsonValue field && field.TryGetValue<string>(out var value))
                GroupName = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_finger_memo"] is JsonValue field && field.TryGetValue<string>(out var value))
                GroupFingerMemo = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_class_text"] is JsonValue field && field.TryGetValue<string>(out var value))
                GroupClassText = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_tags"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                GroupTags = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_member_num"] is JsonValue field && field.TryGetValue<long>(out var value))
                GroupMemberNum = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["union_group_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionGroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(GroupOpenId);
    }
}
