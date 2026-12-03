using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>。查询一次，不建立网关连接。</summary>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    public async Task<GlobalMenuResponse> GetGlobalMenuAsync(string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/menu";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GlobalMenuResponse>(path, token!, "查询全局自定义菜单").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>。</summary>
    /// <inheritdoc cref="GetGlobalMenuAsync"/>
    public GlobalMenuResponse GetGlobalMenu(string? token = null) =>
        GetGlobalMenuAsync(token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="scope">必填。单聊 c2c、群聊 group、文字子频道 channel 或频道私信 dm。</param>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="limit">每页拉取条数，默认 20，最大 50。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<CommandPanelsResponse> GetCommandPanelsAsync(string scope, string? cursor = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (scope is not ("c2c" or "group" or "channel" or "dm")) throw new ArgumentOutOfRangeException(nameof(scope));
        if (limit is <= 0 or > 50) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = WithQuery("/v2/panels", ("scope", scope), ("cursor", cursor), ("limit", limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<CommandPanelsResponse>(path, token!, "查询指令面板列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>。</summary>
    /// <inheritdoc cref="GetCommandPanelsAsync"/>
    public CommandPanelsResponse GetCommandPanels(string scope, string? cursor = null, int? limit = null, string? token = null) =>
        GetCommandPanelsAsync(scope, cursor, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.get.html">查询指令面板详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="panel_id">指令面板 ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<CommandPanelResponse> GetCommandPanelAsync(string panel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/panels/{PathSegment(panel_id, nameof(panel_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<CommandPanelResponse>(path, token!, "查询指令面板详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.get.html">查询指令面板详情</see>。</summary>
    /// <inheritdoc cref="GetCommandPanelAsync"/>
    public CommandPanelResponse GetCommandPanel(string panel_id, string? token = null) =>
        GetCommandPanelAsync(panel_id, token).GetAwaiter().GetResult();
}
