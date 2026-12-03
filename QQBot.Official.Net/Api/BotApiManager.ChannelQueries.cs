using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.get.html">获取子频道详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">要查询的子频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ChannelResponse> GetChannelAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ChannelResponse>(path, token!, "获取子频道详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.get.html">获取子频道详情</see>。</summary>
    /// <inheritdoc cref="GetChannelAsync"/>
    public ChannelResponse GetChannel(string channel_id, string? token = null) =>
        GetChannelAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/get_online_nums.html">获取子频道在线成员数</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">要查询的子频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ChannelOnlineCountResponse> GetChannelOnlineMemberCountAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/online_nums";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ChannelOnlineCountResponse>(path, token!, "获取子频道在线成员数").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/get_online_nums.html">获取子频道在线成员数</see>。</summary>
    /// <inheritdoc cref="GetChannelOnlineMemberCountAsync"/>
    public ChannelOnlineCountResponse GetChannelOnlineMemberCount(string channel_id, string? token = null) =>
        GetChannelOnlineMemberCountAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_permissions.html">获取子频道用户权限</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">要查询的子频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="user_id">频道成员的用户 ID，不是真实 QQ 号（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ChannelMemberPermissionsResponse> GetChannelMemberPermissionsAsync(string channel_id, string user_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/members/{PathSegment(user_id, nameof(user_id))}/permissions";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ChannelMemberPermissionsResponse>(path, token!, "获取子频道用户权限").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_permissions.html">获取子频道用户权限</see>。</summary>
    /// <inheritdoc cref="GetChannelMemberPermissionsAsync"/>
    public ChannelMemberPermissionsResponse GetChannelMemberPermissions(string channel_id, string user_id, string? token = null) =>
        GetChannelMemberPermissionsAsync(channel_id, user_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_roles_permissions.html">获取子频道身份组权限</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">要查询的子频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="role_id">频道身份组 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ChannelRolePermissionsResponse> GetChannelRolePermissionsAsync(string channel_id, string role_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/roles/{PathSegment(role_id, nameof(role_id))}/permissions";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ChannelRolePermissionsResponse>(path, token!, "获取子频道身份组权限").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_roles_permissions.html">获取子频道身份组权限</see>。</summary>
    /// <inheritdoc cref="GetChannelRolePermissionsAsync"/>
    public ChannelRolePermissionsResponse GetChannelRolePermissions(string channel_id, string role_id, string? token = null) =>
        GetChannelRolePermissionsAsync(channel_id, role_id, token).GetAwaiter().GetResult();
}
