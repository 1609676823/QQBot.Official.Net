using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套数据（GroupJoinRequest），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupJoinRequest
{
    /// <summary>该条入群申请的 ID，可在处理对应申请时回传。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("join_request_id")] public string? JoinRequestId { get; private set; }

    /// <summary>平台对本条入群申请返回的安全提示文本。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("risk_tips")] public string? RiskTips { get; private set; }

    /// <summary>用户在应用/开放平台下的统一标识（如有）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>申请人 openid。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; private set; }

    /// <summary>申请人昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>申请时间戳（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("apply_at")] public string? ApplyAt { get; private set; }

    /// <summary>申请来源：self_apply 主动申请，invited 被邀请。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("apply_source")] public string? ApplySource { get; private set; }

    /// <summary>邀请人 openid（apply_source=invited 时有效）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("invited_by")] public string? InvitedBy { get; private set; }

    /// <summary>是否为机器人账号。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; private set; }

    /// <summary>用户入群验证方式。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("verify_info")] public GroupJoinVerification? VerifyInfo { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupJoinRequest。</returns>
    internal static GroupJoinRequest FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupJoinRequest();
        try
        {
            if (fields["join_request_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.JoinRequestId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["risk_tips"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.RiskTips = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["apply_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ApplyAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["apply_source"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ApplySource = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["invited_by"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.InvitedBy = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["verify_info"] is JsonObject child)
                item.VerifyInfo = GroupJoinVerification.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
