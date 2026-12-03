namespace QQBot.Official.Net.Models.Connection;

/// <summary>一次令牌交换的结果。不要将 access_token 写入日志。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
public sealed class AppAccessToken
{
    /// <summary>保存已校验的令牌响应，不缓存或刷新令牌。</summary>
    /// <param name="access_token">响应中非空的访问令牌。</param>
    /// <param name="expires_in">响应中大于零的有效秒数。</param>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    internal AppAccessToken(string access_token, long expires_in)
    {
        this.access_token = access_token;
        this.expires_in = expires_in;
    }

    /// <summary>官方签发的机器人访问凭证；用于后续接口鉴权，不要输出到日志或异常。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public string access_token { get; }

    /// <summary>本次令牌有效时长，单位为秒。它不是到期时间戳，也不保证每次签发都相同。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public long expires_in { get; }
}
