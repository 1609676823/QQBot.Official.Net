using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_batch_remove_members.post.html">群成员批量移除</see>；本次操作只提交一次。</summary>
    /// <param name="group_openid">目标群的 OpenID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<GroupMembersRemovedResponse> RemoveGroupMembersAsync(string group_openid, RemoveGroupMembersRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/batch_remove_members";
        if (request is null) throw new ArgumentNullException(nameof(request));
        ValidateOperationIds(request.member_openids, 20, nameof(request.member_openids));
        return SendOperationAsync<GroupMembersRemovedResponse>(HttpMethod.Post, path, request, token, "群成员批量移除");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_batch_remove_members.post.html">群成员批量移除</see>。</summary>
    /// <inheritdoc cref="RemoveGroupMembersAsync"/>
    public GroupMembersRemovedResponse RemoveGroupMembers(string group_openid, RemoveGroupMembersRequest request, string? token = null) =>
        RemoveGroupMembersAsync(group_openid, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_approval_join_request_member_openid.post.html">入群申请审批</see>；本次操作只提交一次。</summary>
    /// <param name="group_openid">目标群的 OpenID。</param>
    /// <param name="member_openid">入群申请用户的成员 OpenID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>服务端确认无业务结果时完成。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task ReviewGroupJoinRequestAsync(string group_openid, string member_openid, GroupJoinReviewRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/approval_join_request/{PathSegment(member_openid, nameof(member_openid))}";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.op is not ("approve" or "decline") || (request.op == "approve" &&
            (request.reject_reason is not null || request.add_to_member_blacklist is not null)))
            throw new ArgumentException("审批需指定 approve 或 decline；仅拒绝时可填写拒绝理由及拉黑选项。", nameof(request));
        return SendNoContentOperationAsync(HttpMethod.Post, path, request, token, "入群申请审批");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_approval_join_request_member_openid.post.html">入群申请审批</see>。</summary>
    /// <inheritdoc cref="ReviewGroupJoinRequestAsync"/>
    public void ReviewGroupJoinRequest(string group_openid, string member_openid, GroupJoinReviewRequest request, string? token = null) =>
        ReviewGroupJoinRequestAsync(group_openid, member_openid, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.post.html">创建入群自动审批策略</see>；本次操作只提交一次。</summary>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<GroupStrategyCreatedResponse> CreateGroupJoinStrategyAsync(CreateGroupStrategyRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/groups/join_approval_strategy";
        if (request is null) throw new ArgumentNullException(nameof(request));
        ValidateStrategyGroups(request.group_openids, request.group_ids);
        ValidateStrategyOptions(request.is_enable, request.remark, request.expire_at);
        return SendOperationAsync<GroupStrategyCreatedResponse>(HttpMethod.Post, path, request, token, "创建入群自动审批策略");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.post.html">创建入群自动审批策略</see>。</summary>
    /// <inheritdoc cref="CreateGroupJoinStrategyAsync"/>
    public GroupStrategyCreatedResponse CreateGroupJoinStrategy(CreateGroupStrategyRequest request, string? token = null) =>
        CreateGroupJoinStrategyAsync(request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.patch.html">修改入群自动审批策略</see>；本次操作只提交一次。</summary>
    /// <param name="strategy_id">要操作的自动审批策略 ID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<GroupStrategyUpdatedResponse> UpdateGroupJoinStrategyAsync(string strategy_id, UpdateGroupStrategyRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/join_approval_strategy/{PathSegment(strategy_id, nameof(strategy_id))}";
        if (request is null) throw new ArgumentNullException(nameof(request));
        ValidateStrategyOptions(request.is_enable, request.remark, request.expire_at);
        if (request.group_action is { } action)
        {
            if (action.op is not ("add" or "del")) throw new ArgumentException("关联群操作应为 add 或 del。", nameof(request));
            ValidateStrategyGroups(action.group_openids, action.group_ids);
        }
        return SendOperationAsync<GroupStrategyUpdatedResponse>(new HttpMethod("PATCH"), path, request, token, "修改入群自动审批策略");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.patch.html">修改入群自动审批策略</see>。</summary>
    /// <inheritdoc cref="UpdateGroupJoinStrategyAsync"/>
    public GroupStrategyUpdatedResponse UpdateGroupJoinStrategy(string strategy_id, UpdateGroupStrategyRequest request, string? token = null) =>
        UpdateGroupJoinStrategyAsync(strategy_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_execute.post.html">执行入群自动审批策略</see>；本次操作只提交一次。</summary>
    /// <param name="strategy_id">要操作的自动审批策略 ID。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>请求获受理时完成；不等待服务器的全量扫描结束。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task ExecuteGroupJoinStrategyAsync(string strategy_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/join_approval_strategy/{PathSegment(strategy_id, nameof(strategy_id))}/execute";
        return SendNoContentOperationAsync(HttpMethod.Post, path, new EmptyGroupStrategyRequest(), token, "执行入群自动审批策略");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_execute.post.html">执行入群自动审批策略</see>。</summary>
    /// <inheritdoc cref="ExecuteGroupJoinStrategyAsync"/>
    public void ExecuteGroupJoinStrategy(string strategy_id, string? token = null) =>
        ExecuteGroupJoinStrategyAsync(strategy_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_whitelist_users.post.html">修改入群自动审批策略的白名单号码</see>；本次操作只提交一次。</summary>
    /// <param name="strategy_id">要操作的自动审批策略 ID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<GroupStrategyWhitelistResponse> UpdateGroupStrategyWhitelistAsync(string strategy_id, StrategyWhitelistRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/join_approval_strategy/{PathSegment(strategy_id, nameof(strategy_id))}/whitelist_users";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.op is not ("add" or "del")) throw new ArgumentException("白名单操作应为 add 或 del。", nameof(request));
        ValidateOperationIds(request.whitelist_users, 10000, nameof(request.whitelist_users));
        return SendOperationAsync<GroupStrategyWhitelistResponse>(HttpMethod.Post, path, request, token, "修改入群自动审批策略的白名单号码");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_whitelist_users.post.html">修改入群自动审批策略的白名单号码</see>。</summary>
    /// <inheritdoc cref="UpdateGroupStrategyWhitelistAsync"/>
    public GroupStrategyWhitelistResponse UpdateGroupStrategyWhitelist(string strategy_id, StrategyWhitelistRequest request, string? token = null) =>
        UpdateGroupStrategyWhitelistAsync(strategy_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.delete.html">删除入群自动审批策略</see>；本次操作只提交一次。</summary>
    /// <param name="strategy_id">要操作的自动审批策略 ID。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>服务端确认无业务结果时完成。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task DeleteGroupJoinStrategyAsync(string strategy_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/join_approval_strategy/{PathSegment(strategy_id, nameof(strategy_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, path, new EmptyGroupStrategyRequest(), token, "删除入群自动审批策略");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.delete.html">删除入群自动审批策略</see>。</summary>
    /// <inheritdoc cref="DeleteGroupJoinStrategyAsync"/>
    public void DeleteGroupJoinStrategy(string strategy_id, string? token = null) =>
        DeleteGroupJoinStrategyAsync(strategy_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.post.html">群黑名单操作</see>；本次操作只提交一次。</summary>
    /// <param name="group_openid">目标群的 OpenID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<GroupBlacklistUpdatedResponse> UpdateGroupBlacklistAsync(string group_openid, GroupBlacklistRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/member_blacklist";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.op is not ("add" or "del")) throw new ArgumentException("黑名单操作应为 add 或 del。", nameof(request));
        ValidateOperationIds(request.member_openids, 20, nameof(request.member_openids));
        return SendOperationAsync<GroupBlacklistUpdatedResponse>(HttpMethod.Post, path, request, token, "群黑名单操作");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.post.html">群黑名单操作</see>。</summary>
    /// <inheritdoc cref="UpdateGroupBlacklistAsync"/>
    public GroupBlacklistUpdatedResponse UpdateGroupBlacklist(string group_openid, GroupBlacklistRequest request, string? token = null) =>
        UpdateGroupBlacklistAsync(group_openid, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.post.html">设置群成员禁言</see>；本次操作只提交一次。</summary>
    /// <param name="group_openid">目标群的 OpenID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>服务端确认无业务结果时完成。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task SetGroupMemberMuteAsync(string group_openid, GroupMuteRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/restrict_chat_setting";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.members is { } changes)
        {
            if (changes.Length > 20) throw new ArgumentOutOfRangeException(nameof(request), "每次最多设置二十人。");
            foreach (var change in changes)
            {
                if (change is null || string.IsNullOrWhiteSpace(change.member_openid) || change.op is not ("add" or "update" or "del"))
                    throw new ArgumentException("每项需要成员 OpenID 和有效的禁言操作。", nameof(request));
                if (change.mute_expire_at is { } expires && !(change.op == "del" && expires.Length == 0))
                    ValidateGroupTimestamp(expires, nameof(change.mute_expire_at));
            }
        }
        return SendNoContentOperationAsync(HttpMethod.Post, path, request, token, "设置群成员禁言");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.post.html">设置群成员禁言</see>。</summary>
    /// <inheritdoc cref="SetGroupMemberMuteAsync"/>
    public void SetGroupMemberMute(string group_openid, GroupMuteRequest request, string? token = null) =>
        SetGroupMemberMuteAsync(group_openid, request, token).GetAwaiter().GetResult();

    /// <summary>自动审批策略只接受一种群标识；不将 QQ 群号转换成 OpenID。</summary>
    /// <param name="group_openids">群 OpenID 列表。</param>
    /// <param name="group_ids">uint64 群号列表。</param>
    private static void ValidateStrategyGroups(string[]? group_openids, ulong[]? group_ids)
    {
        if ((group_openids is null) == (group_ids is null))
            throw new ArgumentException("群 OpenID 和群号必须二选一。", nameof(group_openids));
        if (group_openids != null) ValidateOperationIds(group_openids, 100, nameof(group_openids));
        if (group_ids != null && (group_ids.Length == 0 || group_ids.Length > 100 || group_ids.Contains(0ul)))
            throw new ArgumentException("群号列表无效。", nameof(group_ids));
    }

    /// <summary>核对创建和修改策略时相同的启用状态、备注长度和显式到期时间。</summary>
    /// <param name="is_enable">on/off；省略时由平台处理。</param>
    /// <param name="remark">最多 255 字的备注。</param>
    /// <param name="expire_at">RFC3339 到期时间；不传时由平台决定。</param>
    private static void ValidateStrategyOptions(string? is_enable, string? remark, string? expire_at)
    {
        if (is_enable is not (null or "on" or "off")) throw new ArgumentException("策略状态应为 on 或 off。", nameof(is_enable));
        if (remark?.Length > 255) throw new ArgumentOutOfRangeException(nameof(remark), "备注最多 255 个字符。");
        if (expire_at is not null) ValidateGroupTimestamp(expire_at, nameof(expire_at));
    }

    /// <summary>在联网前验证日历日期、时分秒与显式时区。不按本机时钟判断到期或截断小数秒，提交时保留原文。</summary>
    /// <param name="value">平台字段要求的 RFC3339 时间字符串。</param>
    /// <param name="parameter">用于本地参数异常的业务字段名，不包含值。</param>
    /// <exception cref="ArgumentException">时间字符串不包含合法的日期、时间和时区。</exception>
    private static void ValidateGroupTimestamp(string value, string parameter)
    {
        // RFC3339 允许小数秒超过 .NET 的七位 tick 精度；时区可为 Z 或 ±HH:MM。
        const string timestamp = @"\A[0-9]{4}-[0-9]{2}-[0-9]{2}[Tt](?:[01][0-9]|2[0-3]):[0-5][0-9]:(?:[0-5][0-9]|60)(?:\.[0-9]+)?(?:[Zz]|[+-](?:[01][0-9]|2[0-3]):[0-5][0-9])\z";
        if (!Regex.IsMatch(value, timestamp, RegexOptions.CultureInvariant) ||
            !DateTime.TryParseExact(value.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ArgumentException("到期时间必须是带时区的 RFC3339 时间。", parameter);
    }
}
