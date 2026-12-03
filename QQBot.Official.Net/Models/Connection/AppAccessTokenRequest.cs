using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Connection;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>的 JSON 请求体。两个字段均必填，不应输出请求原文。</summary>
/// <param name="appId">本次交换选定的机器人应用 ID。</param>
/// <param name="clientSecret">本次交换选定的应用密钥。</param>
internal sealed class AppAccessTokenRequest(string appId, string clientSecret)
{
    /// <summary>必填，开放平台提供的机器人应用 ID。</summary>
    [JsonPropertyName("appId")]
    public string appId { get; } = appId;

    /// <summary>必填，开放平台提供的应用密钥；不得出现在日志或异常中。</summary>
    [JsonPropertyName("clientSecret")]
    public string clientSecret { get; } = clientSecret;
}
