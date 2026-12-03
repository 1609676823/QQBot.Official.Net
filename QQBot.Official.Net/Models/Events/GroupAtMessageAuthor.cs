using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>群 @ 消息的发送者 d.author。只保存本模型使用的官方字段；扩展字段保留在根模型的原文中。</summary>
public sealed class GroupAtMessageAuthor
{
    /// <summary>从已解析的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人消息</see>节点逐项读取，单个坏字段不影响其余字段。</summary>
    /// <param name="node">事件体中的 author 对象。</param>
    internal GroupAtMessageAuthor(JsonObject node)
    {
        try
        {
            if (node["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["member_role"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberRole = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["member_nickname"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberNickname = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>发送者在本群的成员 OpenID；缺失时为 null，不用其他 ID 补齐。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; }

    /// <summary>可选的用户 OpenID，区别于群成员 OpenID；缺失时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>可选的用户昵称；缺失时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; }

    /// <summary>关联第三方应用时可能下发的用户 OpenID；缺失时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; }

    /// <summary>可选的群内角色原值，不代表机器人已获授权。</summary>
    [JsonPropertyName("member_role")] public string? MemberRole { get; }

    /// <summary>可选的群内昵称；缺失时为 null。</summary>
    [JsonPropertyName("member_nickname")] public string? MemberNickname { get; }

    /// <summary>可选的布尔标记，指示发送者是否为机器人；缺失或错型时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; }
}
