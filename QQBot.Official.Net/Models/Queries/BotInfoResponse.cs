using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>的一份 HTTP 响应。未知字段保留在原文中，不妨碍读取已知字段。</summary>
/// <remarks>完整响应可能含标识、链接和扩展信息；不要将原文写入日志。重新赋值原文只影响这个对象，不会发起网络请求。</remarks>
public sealed class BotInfoResponse
{
    private string? originalText;

    /// <summary>创建空的资料模型。给 <see cref="realJsonstring"/> 赋值后即可读取字段。</summary>
    public BotInfoResponse() { }

    /// <summary>HTTP 响应的完整原文，不参与序列化。即使解析失败也保留最后一次输入。</summary>
    [JsonIgnore]
    public string? realJsonstring
    {
        get => originalText;
        set => DeserializeRequest(value);
    }

    /// <summary>机器人 ID；查询成功时必须是非空白字符串。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>机器人的用户名，可空。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>头像地址的原始字符串，可空；SDK 不访问该地址。</summary>
    [JsonPropertyName("avatar")] public string? Avatar { get; private set; }

    /// <summary>是否为机器人；缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; private set; }

    /// <summary>跨应用统一用户 OpenID；需特殊申请，未提供或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>跨应用统一用户账号；需特殊申请，未提供或类型不符时为 null。</summary>
    [JsonPropertyName("union_user_account")] public string? UnionUserAccount { get; private set; }

    /// <summary>官方示例中的机器人分享地址，可空；SDK 不访问该地址。</summary>
    [JsonPropertyName("share_url")] public string? ShareUrl { get; private set; }

    /// <summary>官方示例中的欢迎词，可空，保留原有空白。</summary>
    [JsonPropertyName("welcome_msg")] public string? WelcomeMsg { get; private set; }

    /// <summary>本次响应是否显式给出了非零或无法解释的错误码。</summary>
    internal bool HasPlatformError { get; private set; }

    /// <summary>清除旧字段后，逐项解析一份<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">机器人详情</see>响应。字段缺失或类型不符只影响本项。</summary>
    /// <param name="json">未修改的完整响应文本；包括空白、畸形文本或 null。</param>
    public void DeserializeRequest(string? json)
    {
        originalText = json;
        Id = Username = Avatar = UnionOpenId = UnionUserAccount = ShareUrl = WelcomeMsg = null;
        Bot = null;
        HasPlatformError = false;
        if (string.IsNullOrWhiteSpace(json)) return;

        JsonObject fields;
        try
        {
            if (JsonNode.Parse(json!) is not JsonObject root) return;
            _ = root.Count; // 延迟展开的根对象若有重复键，不将其解释为有效资料。
            fields = root;
        }
        catch (Exception error) when (IsInvalidField(error)) { return; }

        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["avatar"] is JsonValue field && field.TryGetValue<string>(out var value))
                Avatar = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["union_user_account"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionUserAccount = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["share_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                ShareUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (fields["welcome_msg"] is JsonValue field && field.TryGetValue<string>(out var value))
                WelcomeMsg = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }

        // 错误码可以缺席；显式 null、格式错误、越界或非零均不能当作成功。
        foreach (string key in new[] { "code", "err_code" })
        {
            try
            {
                if (!fields.TryGetPropertyValue(key, out var node)) continue;
                long? code = null;
                if (node is JsonValue field && field.TryGetValue<JsonElement>(out var scalar))
                {
                    if (scalar.ValueKind == JsonValueKind.Number && scalar.TryGetInt64(out var number))
                        code = Convert.ToInt64(number, CultureInfo.InvariantCulture);
                    else if (scalar.ValueKind == JsonValueKind.String && scalar.GetString() is string digits &&
                        digits.IndexOf('\0') < 0 && long.TryParse(digits, NumberStyles.AllowLeadingSign,
                            CultureInfo.InvariantCulture, out var parsed))
                        code = Convert.ToInt64(parsed, CultureInfo.InvariantCulture);
                }
                if (code != 0) HasPlatformError = true;
            }
            catch (Exception error) when (IsInvalidField(error)) { HasPlatformError = true; }
        }
    }

    /// <summary>只隔离 JSON 节点解码和字段转换错误，不吞掉网络或取消异常。</summary>
    /// <param name="error">当前字段的异常。</param>
    /// <returns>字段需要视为无效时为 true。</returns>
    private static bool IsInvalidField(Exception error) =>
        error is JsonException or InvalidOperationException or ArgumentException or FormatException or OverflowException;
}
