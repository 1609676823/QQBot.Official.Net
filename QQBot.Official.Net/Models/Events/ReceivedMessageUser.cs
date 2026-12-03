using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">消息中的用户或提及对象，按实际到达的标识读取，不互相填补</see>。</summary>
public sealed class ReceivedMessageUser
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedMessageUser(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value))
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
            if (node["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["user_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UserOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_user_account"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionUserAccount = Convert.ToString(value, CultureInfo.InvariantCulture);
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
        try
        {
            if (node["is_you"] is JsonValue field && field.TryGetValue<bool>(out var value))
                IsYou = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["scope"] is JsonValue field && field.TryGetValue<string>(out var value))
                Scope = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>用户 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>用户昵称；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; }

    /// <summary>头像地址，可能带签名；不参与二次序列化；字段缺失或类型不符时为 null。</summary>
    [JsonIgnore, JsonPropertyName("avatar")] public string? Avatar { get; }

    /// <summary>是否机器人；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; }

    /// <summary>群内的成员 OpenID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; }

    /// <summary>QQ 单聊用户 OpenID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("user_openid")] public string? UserOpenId { get; }

    /// <summary>跨应用用户标识；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; }

    /// <summary>绑定应用返回的用户账号；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_user_account")] public string? UnionUserAccount { get; }

    /// <summary>群成员角色；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_role")] public string? MemberRole { get; }

    /// <summary>群昵称；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_nickname")] public string? MemberNickname { get; }

    /// <summary>是否提及当前机器人；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("is_you")] public bool? IsYou { get; }

    /// <summary>提及范围 all 或 single；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("scope")] public string? Scope { get; }
}
