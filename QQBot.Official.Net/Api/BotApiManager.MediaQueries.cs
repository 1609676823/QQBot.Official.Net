using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>。查询一次，不建立网关连接。</summary>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    public async Task<BotMediaImagesResponse> GetMediaImagesAsync(string? cursor = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = WithQuery("/v2/media-images", ("cursor", cursor));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<BotMediaImagesResponse>(path, token!, "查询有效图片").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>。</summary>
    /// <inheritdoc cref="GetMediaImagesAsync"/>
    public BotMediaImagesResponse GetMediaImages(string? cursor = null, string? token = null) =>
        GetMediaImagesAsync(cursor, token).GetAwaiter().GetResult();
}
