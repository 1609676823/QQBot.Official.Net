using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html">获取机器人群内状态</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupBotStateResponse : QueryResponse
{
    /// <summary>机器人在所查群内的成员 OpenID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; private set; }

    /// <summary>入群时间戳（RFC3339格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <summary>是否接收主动推送。true: 接受主动推送。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("allow_proactive_msg")] public bool? AllowProactiveMsg { get; private set; }

    /// <summary>机器人在群中的消息接收设置：all、only_mention 或 mention_and_context。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("recv_msg_setting")] public string? RecvMsgSetting { get; private set; }

    /// <summary>群成员角色 member-普通成员，owner-群主，admin-管理员。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_role")] public string? MemberRole { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        MemberOpenId = null;
        JoinedAt = null;
        AllowProactiveMsg = null;
        RecvMsgSetting = null;
        MemberRole = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields?["allow_proactive_msg"] is JsonValue field && field.TryGetValue<bool>(out var value))
                AllowProactiveMsg = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["recv_msg_setting"] is JsonValue field && field.TryGetValue<string>(out var value))
                RecvMsgSetting = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["member_role"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberRole = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(MemberOpenId);
    }
}
