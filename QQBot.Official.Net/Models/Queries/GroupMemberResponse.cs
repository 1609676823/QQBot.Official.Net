using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members_member_openid.get.html">获取群成员信息</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupMemberResponse : QueryResponse
{
    /// <summary>所列用户在该群内的成员 OpenID，不是真实 QQ 号。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; private set; }

    /// <summary>用户昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>群成员角色 member-普通成员，owner-群主，admin-管理员。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_role")] public string? MemberRole { get; private set; }

    /// <summary>是否机器人。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; private set; }

    /// <summary>入群时间戳（RFC3339格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <summary>用户在应用/开放平台下的统一标识（如有）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        MemberOpenId = null;
        Username = null;
        MemberRole = null;
        Bot = null;
        JoinedAt = null;
        UnionOpenId = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["member_role"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberRole = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(MemberOpenId);
    }
}
