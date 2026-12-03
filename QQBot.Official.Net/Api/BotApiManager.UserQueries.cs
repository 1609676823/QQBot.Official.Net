using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_info.get.html">获取用户基本信息</see>。查询一次，不建立网关连接。</summary>
    /// <param name="user_openid">与机器人有好友关系的用户 OpenID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<BotUserInfoResponse> GetUserInfoAsync(string user_openid, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/info";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<BotUserInfoResponse>(path, token!, "获取用户基本信息").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_info.get.html">获取用户基本信息</see>。</summary>
    /// <inheritdoc cref="GetUserInfoAsync"/>
    public BotUserInfoResponse GetUserInfo(string user_openid, string? token = null) =>
        GetUserInfoAsync(user_openid, token).GetAwaiter().GetResult();
}
