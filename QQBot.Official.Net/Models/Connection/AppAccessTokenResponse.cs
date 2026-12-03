using System.Text.Json;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Connection;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>的响应字段；缺失或不符合字段类型时保留为空，不能直接作为有效凭证使用。</summary>
internal sealed class AppAccessTokenResponse
{
    /// <summary>成功时必填，平台签发给机器人的访问凭证；不写入日志。</summary>
    [JsonPropertyName("access_token")]
    public string? access_token { get; }

    /// <summary>成功时必填，访问凭证的有效秒数；兼容官方示例中的整数字符串。</summary>
    [JsonPropertyName("expires_in")]
    public long? expires_in { get; }

    /// <summary>先判断平台错误，再逐字段读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">令牌响应</see>；不保留原文或远端错误提示。</summary>
    /// <param name="json">一次响应的 JSON 根元素，只在本次构造中访问。</param>
    /// <exception cref="BotAuthenticationException">根不是对象，或返回的业务错误码无效、非零。</exception>
    internal AppAccessTokenResponse(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object)
            throw new BotAuthenticationException("令牌响应格式无效。");
        if (HttpErrorCodeAndExpiry.HasErrorCode(json, "code"))
            throw new BotAuthenticationException("平台拒绝了令牌交换。");

        if (json.TryGetProperty(nameof(access_token), out var credential) && credential.ValueKind == JsonValueKind.String)
            access_token = credential.GetString();
        if (json.TryGetProperty(nameof(expires_in), out var expiry))
            expires_in = HttpErrorCodeAndExpiry.ReadInteger(expiry);
    }
}
