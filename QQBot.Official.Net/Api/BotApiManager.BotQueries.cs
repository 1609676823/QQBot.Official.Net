using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>的地址。</summary>
    private static readonly Uri BotInfoEndpoint = new("https://api.bot.qq.com/users/@me");

    /// <summary>查询机器人详情。使用传入令牌所代表的身份；没有令牌时使用本客户端的凭据。不建立网关连接。</summary>
    /// <param name="token">可直接复用的原始访问令牌（不含 QQBot 前缀）；省略、为 null 或空白时，用本客户端凭据换取一次。</param>
    /// <returns>HTTP 和业务校验通过后的资料及完整 JSON 正文；调用方无需释放结果。原文可能含用户资料，不要记录。</returns>
    /// <exception cref="BotAuthenticationException">未提供可用令牌，且本次换取令牌失败；未请求机器人详情。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放或正在释放。</exception>
    /// <exception cref="BotApiException">HTTP 请求失败、错误码无效或非零，或结果缺少有效机器人 ID。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public async Task<BotInfoResponse> GetBotInfoAsync(string? token = null)
    {
        owner.ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, BotInfoEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("QQBot", token);
            using var response = await httpClient.SendAsync(request).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new BotApiException($"获取机器人详情失败（HTTP {(int)response.StatusCode}）。");

            using var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var reader = new StreamReader(body, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            var text = await reader.ReadToEndAsync().ConfigureAwait(false);
            var result = new BotInfoResponse { realJsonstring = text };
            if (result.HasPlatformError || string.IsNullOrWhiteSpace(result.Id))
                throw new BotApiException("机器人详情响应未通过校验。");
            return result;
        }
        catch (BotApiException) { throw; }
        catch (Exception)
        {
            // 传输或解码异常可能携带鉴权头、响应正文或扩展字段，不能原样交付。
            throw new BotApiException("无法获取或读取机器人详情。");
        }
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>。</summary>
    /// <inheritdoc cref="GetBotInfoAsync"/>
    public BotInfoResponse GetBotInfo(string? token = null) =>
        GetBotInfoAsync(token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="before">获取此 guild_id 之前的数据，先反序再分页。</param>
    /// <param name="after">获取此 guild_id 之后的数据；若同时给定 before，则 after 不生效。</param>
    /// <param name="limit">每页拉取条数，默认 100，最大 100。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<BotGuildsResponse> GetBotGuildsAsync(string? before = null, string? after = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit is <= 0 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = WithQuery("/users/@me/guilds", ("before", before), ("after", after), ("limit", limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<BotGuildsResponse>(path, token!, "获取机器人频道列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>。</summary>
    /// <inheritdoc cref="GetBotGuildsAsync"/>
    public BotGuildsResponse GetBotGuilds(string? before = null, string? after = null, int? limit = null, string? token = null) =>
        GetBotGuildsAsync(before, after, limit, token).GetAwaiter().GetResult();
}
