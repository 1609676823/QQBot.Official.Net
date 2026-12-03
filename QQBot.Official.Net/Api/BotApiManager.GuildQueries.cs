using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id.get.html">获取频道详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildResponse> GetGuildAsync(string guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildResponse>(path, token!, "获取频道详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id.get.html">获取频道详情</see>。</summary>
    /// <inheritdoc cref="GetGuildAsync"/>
    public GuildResponse GetGuild(string guild_id, string? token = null) =>
        GetGuildAsync(guild_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildChannelsResponse> GetGuildChannelsAsync(string guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/channels";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildChannelsResponse>(path, token!, "获取子频道列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>。</summary>
    /// <inheritdoc cref="GetGuildChannelsAsync"/>
    public GuildChannelsResponse GetGuildChannels(string guild_id, string? token = null) =>
        GetGuildChannelsAsync(guild_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="after">上页最后一位成员的 user.id；首次为字符串 0，默认 0，官网未列长度上限。</param>
    /// <param name="limit">本页请求的成员数，1–400，默认 1，最多 400；返回数不一定等于此值。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<GuildMembersResponse> GetGuildMembersAsync(string guild_id, string? after = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit.HasValue && (limit.Value < 1 || limit.Value > 400)) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = WithQuery($"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members", ("after", after), ("limit", limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildMembersResponse>(path, token!, "获取频道成员列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>。</summary>
    /// <inheritdoc cref="GetGuildMembersAsync"/>
    public GuildMembersResponse GetGuildMembers(string guild_id, string? after = null, int? limit = null, string? token = null) =>
        GetGuildMembersAsync(guild_id, after, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_member.html">获取频道成员详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="user_id">频道成员的用户 ID，不是真实 QQ 号（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildMemberResponse> GetGuildMemberAsync(string guild_id, string user_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members/{PathSegment(user_id, nameof(user_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildMemberResponse>(path, token!, "获取频道成员详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_member.html">获取频道成员详情</see>。</summary>
    /// <inheritdoc cref="GetGuildMemberAsync"/>
    public GuildMemberResponse GetGuildMember(string guild_id, string user_id, string? token = null) =>
        GetGuildMemberAsync(guild_id, user_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_role_members.html">获取频道身份组成员列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="role_id">频道身份组 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="start_index">翻页时原样传入上次返回的 next；首次为字符串 0，默认 0，官网未列长度上限。</param>
    /// <param name="limit">本页请求的成员数，1–400，默认 1，最多 400；返回数不一定等于此值。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<GuildRoleMembersResponse> GetGuildRoleMembersAsync(string guild_id, string role_id, string? start_index = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit.HasValue && (limit.Value < 1 || limit.Value > 400)) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = WithQuery($"/guilds/{PathSegment(guild_id, nameof(guild_id))}/roles/{PathSegment(role_id, nameof(role_id))}/members", ("start_index", start_index), ("limit", limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildRoleMembersResponse>(path, token!, "获取频道身份组成员列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_role_members.html">获取频道身份组成员列表</see>。</summary>
    /// <inheritdoc cref="GetGuildRoleMembersAsync"/>
    public GuildRoleMembersResponse GetGuildRoleMembers(string guild_id, string role_id, string? start_index = null, int? limit = null, string? token = null) =>
        GetGuildRoleMembersAsync(guild_id, role_id, start_index, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildRolesResponse> GetGuildRolesAsync(string guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/roles";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildRolesResponse>(path, token!, "获取频道身份组列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>。</summary>
    /// <inheritdoc cref="GetGuildRolesAsync"/>
    public GuildRolesResponse GetGuildRoles(string guild_id, string? token = null) =>
        GetGuildRolesAsync(guild_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">要查询的频道 ID（必填，无默认值，官网未列长度上限）。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildApiPermissionsResponse> GetGuildApiPermissionsAsync(string guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/api_permission";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildApiPermissionsResponse>(path, token!, "获取机器人在频道可用权限列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>。</summary>
    /// <inheritdoc cref="GetGuildApiPermissionsAsync"/>
    public GuildApiPermissionsResponse GetGuildApiPermissions(string guild_id, string? token = null) =>
        GetGuildApiPermissionsAsync(guild_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/message_setting.html">获取频道消息频率的设置详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GuildMessageSettingResponse> GetGuildMessageSettingAsync(string guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/message/setting";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GuildMessageSettingResponse>(path, token!, "获取频道消息频率的设置详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/message_setting.html">获取频道消息频率的设置详情</see>。</summary>
    /// <inheritdoc cref="GetGuildMessageSettingAsync"/>
    public GuildMessageSettingResponse GetGuildMessageSetting(string guild_id, string? token = null) =>
        GetGuildMessageSettingAsync(guild_id, token).GetAwaiter().GetResult();
}
