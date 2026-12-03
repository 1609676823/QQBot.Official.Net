using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">入群申请事件体；不会触发自动审批</see>，逐字段读取。</summary>
public sealed class GroupJoinRequestBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupJoinRequestBody(JsonObject node)
    {
        try
        {
            if (node["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["join_request_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                JoinRequestId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["risk_tips"] is JsonValue field && field.TryGetValue<string>(out var value))
                RiskTips = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["apply_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                ApplyAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["apply_source"] is JsonValue field && field.TryGetValue<string>(out var value))
                ApplySource = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["invited_by"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                InvitedBy = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["verify_info"] is JsonObject field) VerifyInfo = new GroupJoinVerification(field);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["auto_approved"] is JsonObject field) AutoApproved = new GroupJoinAutoApproval(field);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>群 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; }

    /// <summary>申请 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("join_request_id")] public string? JoinRequestId { get; }

    /// <summary>平台安全提示；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("risk_tips")] public string? RiskTips { get; }

    /// <summary>跨应用用户 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; }

    /// <summary>群成员 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; }

    /// <summary>用户昵称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; }

    /// <summary>申请时间（RFC3339）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("apply_at")] public string? ApplyAt { get; }

    /// <summary>申请来源；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("apply_source")] public string? ApplySource { get; }

    /// <summary>邀请人的 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("invited_by")] public string? InvitedBy { get; }

    /// <summary>是否机器人账号；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; }

    /// <summary>入群验证信息；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("verify_info")] public GroupJoinVerification? VerifyInfo { get; }

    /// <summary>已自动审批通过时的附加信息；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("auto_approved")] public GroupJoinAutoApproval? AutoApproved { get; }
}
