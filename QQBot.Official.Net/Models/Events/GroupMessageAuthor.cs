using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群全量消息发送者</see>，逐字段读取。</summary>
public sealed class GroupMessageAuthor
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageAuthor(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["avatar"] is JsonValue field && field.TryGetValue<string>(out var value))
                Avatar = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["member_role"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberRole = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["member_nickname"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberNickname = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>对象 ID，不取网关顶层事件 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>用户昵称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; }

    /// <summary>用户头像地址；字段缺失或错型时为 null。</summary>
    [JsonIgnore, JsonPropertyName("avatar")] public string? Avatar { get; }

    /// <summary>是否机器人账号；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; }

    /// <summary>跨应用用户 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; }

    /// <summary>群成员 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; }

    /// <summary>用户在群内的角色；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_role")] public string? MemberRole { get; }

    /// <summary>用户在群内的昵称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("member_nickname")] public string? MemberNickname { get; }
}
