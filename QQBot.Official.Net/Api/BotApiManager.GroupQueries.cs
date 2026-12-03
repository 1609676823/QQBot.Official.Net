using System.Text.Json;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html">获取群基本信息</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GroupInfoResponse> GetGroupInfoAsync(string group_openid, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/info";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupInfoResponse>(path, token!, "获取群基本信息").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html">获取群基本信息</see>。</summary>
    /// <inheritdoc cref="GetGroupInfoAsync"/>
    public GroupInfoResponse GetGroupInfo(string group_openid, string? token = null) =>
        GetGroupInfoAsync(group_openid, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html">获取机器人群内状态</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GroupBotStateResponse> GetGroupBotStateAsync(string group_openid, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/bot_state";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupBotStateResponse>(path, token!, "获取机器人群内状态").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html">获取机器人群内状态</see>。</summary>
    /// <inheritdoc cref="GetGroupBotStateAsync"/>
    public GroupBotStateResponse GetGroupBotState(string group_openid, string? token = null) =>
        GetGroupBotStateAsync(group_openid, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members.get.html">获取群成员列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GroupMembersResponse> GetGroupMembersAsync(string group_openid, string? cursor = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = WithQuery($"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/members", ("cursor", cursor));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupMembersResponse>(path, token!, "获取群成员列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members.get.html">获取群成员列表</see>。</summary>
    /// <inheritdoc cref="GetGroupMembersAsync"/>
    public GroupMembersResponse GetGroupMembers(string group_openid, string? cursor = null, string? token = null) =>
        GetGroupMembersAsync(group_openid, cursor, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members_member_openid.get.html">获取群成员信息</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="member_openid">此群内的成员 OpenID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GroupMemberResponse> GetGroupMemberAsync(string group_openid, string member_openid, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/members/{PathSegment(member_openid, nameof(member_openid))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupMemberResponse>(path, token!, "获取群成员信息").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members_member_openid.get.html">获取群成员信息</see>。</summary>
    /// <inheritdoc cref="GetGroupMemberAsync"/>
    public GroupMemberResponse GetGroupMember(string group_openid, string member_openid, string? token = null) =>
        GetGroupMemberAsync(group_openid, member_openid, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="limit">每页拉取条数，默认 20，最大 50。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<GroupJoinRequestsResponse> GetGroupJoinRequestsAsync(string group_openid, string? cursor = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit is <= 0 or > 50) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/join_request_list";
        var json = cursor is null && limit is null ? null : JsonSerializer.Serialize(new GroupQueryPageRequest(cursor, limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupJoinRequestsResponse>(path, token!, "入群申请列表拉取", json).ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>。</summary>
    /// <inheritdoc cref="GetGroupJoinRequestsAsync"/>
    public GroupJoinRequestsResponse GetGroupJoinRequests(string group_openid, string? cursor = null, int? limit = null, string? token = null) =>
        GetGroupJoinRequestsAsync(group_openid, cursor, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="limit">每页拉取条数，默认 20，最大 50。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<GroupJoinApprovalStrategiesResponse> GetGroupJoinApprovalStrategiesAsync(string? cursor = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit is <= 0 or > 50) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = "/v2/groups/join_approval_strategy";
        var json = cursor is null && limit is null ? null : JsonSerializer.Serialize(new GroupQueryPageRequest(cursor, limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupJoinApprovalStrategiesResponse>(path, token!, "查询入群自动审批策略列表", json).ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>。</summary>
    /// <inheritdoc cref="GetGroupJoinApprovalStrategiesAsync"/>
    public GroupJoinApprovalStrategiesResponse GetGroupJoinApprovalStrategies(string? cursor = null, int? limit = null, string? token = null) =>
        GetGroupJoinApprovalStrategiesAsync(cursor, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="cursor">首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。</param>
    /// <param name="limit">每页拉取条数，默认 20，最大 100。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<GroupMemberBlacklistResponse> GetGroupMemberBlacklistAsync(string group_openid, string? cursor = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit is <= 0 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/member_blacklist";
        var json = cursor is null && limit is null ? null : JsonSerializer.Serialize(new GroupQueryPageRequest(cursor, limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupMemberBlacklistResponse>(path, token!, "群黑名单查询", json).ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>。</summary>
    /// <inheritdoc cref="GetGroupMemberBlacklistAsync"/>
    public GroupMemberBlacklistResponse GetGroupMemberBlacklist(string group_openid, string? cursor = null, int? limit = null, string? token = null) =>
        GetGroupMemberBlacklistAsync(group_openid, cursor, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>。查询一次，不建立网关连接。</summary>
    /// <param name="group_openid">本次查询所在群的 OpenID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<GroupRestrictChatSettingResponse> GetGroupRestrictChatSettingAsync(string group_openid, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/restrict_chat_setting";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<GroupRestrictChatSettingResponse>(path, token!, "查询群禁言状态").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>。</summary>
    /// <inheritdoc cref="GetGroupRestrictChatSettingAsync"/>
    public GroupRestrictChatSettingResponse GetGroupRestrictChatSetting(string group_openid, string? token = null) =>
        GetGroupRestrictChatSettingAsync(group_openid, token).GetAwaiter().GetResult();

}
