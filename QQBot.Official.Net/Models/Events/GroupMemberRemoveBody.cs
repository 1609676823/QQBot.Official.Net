using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_remove.html">群成员退出或被移除的事件体</see>，逐字段读取。</summary>
public sealed class GroupMemberRemoveBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMemberRemoveBody(JsonObject node)
    {
        try
        {
            if (node["timestamp"] is JsonValue field && field.TryGetValue<long>(out var value))
                Timestamp = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["user_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UserOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionGroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>事件发生时间（Unix 秒）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public long? Timestamp { get; }

    /// <summary>群 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; }

    /// <summary>群成员 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; }

    /// <summary>退出成员的用户 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("user_openid")] public string? UserOpenId { get; }

    /// <summary>绑定第三方应用时的跨应用群 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("union_group_openid")] public string? UnionGroupOpenId { get; }
}
