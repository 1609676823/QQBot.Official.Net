using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_info.get.html">获取用户基本信息</see>的响应。完整正文由基类保留。</summary>
public sealed class BotUserInfoResponse : QueryResponse
{
    /// <summary>跨应用关联用户openid，当绑定了3方应用时有效。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>用户名。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>用户头像原图。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("avatar")] public string? Avatar { get; private set; }

    /// <summary>是否接收主动推送。true: 接受主动推送。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("allow_proactive_msg")] public bool? AllowProactiveMsg { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        UnionOpenId = null;
        Username = null;
        Avatar = null;
        AllowProactiveMsg = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields?["avatar"] is JsonValue field && field.TryGetValue<string>(out var value))
                Avatar = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["allow_proactive_msg"] is JsonValue field && field.TryGetValue<bool>(out var value))
                AllowProactiveMsg = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(Username) || !string.IsNullOrWhiteSpace(UnionOpenId) || !string.IsNullOrWhiteSpace(Avatar) || AllowProactiveMsg.HasValue;
    }
}
