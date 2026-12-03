using System.Globalization;
using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/delete_member.html">删除频道成员</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="user_id">频道成员的用户 ID。</param>
    /// <param name="add_blacklist">是否同时将该成员加入频道黑名单。</param>
    /// <param name="delete_history_msg_days">撤回历史消息的天数；可为 0、3、7、15、30 或 -1（全部）。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task RemoveGuildMemberAsync(string guild_id, string user_id, bool? add_blacklist = null, int? delete_history_msg_days = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (delete_history_msg_days is not (null or -1 or 0 or 3 or 7 or 15 or 30))
            throw new ArgumentOutOfRangeException(nameof(delete_history_msg_days));
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members/{PathSegment(user_id, nameof(user_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            new GuildMemberRemovalRequest { add_blacklist = add_blacklist, delete_history_msg_days = delete_history_msg_days }, token, "删除频道成员", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/delete_member.html">删除频道成员</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="RemoveGuildMemberAsync"/>
    public void RemoveGuildMember(string guild_id, string user_id, bool? add_blacklist = null, int? delete_history_msg_days = null, string? token = null) =>
        RemoveGuildMemberAsync(guild_id, user_id, add_blacklist, delete_history_msg_days, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html">创建频道身份组</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="request">按官方字段填写本次操作的请求。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<GuildRoleCreatedResponse> CreateGuildRoleAsync(string guild_id, GuildRoleChangeRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildRoleChange(request);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/roles";
        return SendOperationAsync<GuildRoleCreatedResponse>(HttpMethod.Post, endpoint,
            request, token, "创建频道身份组");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html">创建频道身份组</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="CreateGuildRoleAsync"/>
    public GuildRoleCreatedResponse CreateGuildRole(string guild_id, GuildRoleChangeRequest request, string? token = null) =>
        CreateGuildRoleAsync(guild_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/patch_guild_role.html">修改频道身份组</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="request">按官方字段填写本次操作的请求。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<GuildRoleUpdatedResponse> UpdateGuildRoleAsync(string guild_id, string role_id, GuildRoleChangeRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildRoleChange(request);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/roles/{PathSegment(role_id, nameof(role_id))}";
        return SendOperationAsync<GuildRoleUpdatedResponse>(new HttpMethod("PATCH"), endpoint,
            request, token, "修改频道身份组");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/patch_guild_role.html">修改频道身份组</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="UpdateGuildRoleAsync"/>
    public GuildRoleUpdatedResponse UpdateGuildRole(string guild_id, string role_id, GuildRoleChangeRequest request, string? token = null) =>
        UpdateGuildRoleAsync(guild_id, role_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_role.html">删除频道身份组</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task DeleteGuildRoleAsync(string guild_id, string role_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/roles/{PathSegment(role_id, nameof(role_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除频道身份组", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_role.html">删除频道身份组</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="DeleteGuildRoleAsync"/>
    public void DeleteGuildRole(string guild_id, string role_id, string? token = null) =>
        DeleteGuildRoleAsync(guild_id, role_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/put_guild_member_role.html">添加频道身份组成员</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="user_id">频道成员的用户 ID。</param>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="channel_id">子频道 ID；指定子频道管理员身份组时必填。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task AddGuildMemberRoleAsync(string guild_id, string user_id, string role_id, string? channel_id = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var scope = GuildRoleScope(role_id, channel_id);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members/{PathSegment(user_id, nameof(user_id))}/roles/{PathSegment(role_id, nameof(role_id))}";
        return SendNoContentOperationAsync(HttpMethod.Put, endpoint,
            scope, token, "添加频道身份组成员", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/put_guild_member_role.html">添加频道身份组成员</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="AddGuildMemberRoleAsync"/>
    public void AddGuildMemberRole(string guild_id, string user_id, string role_id, string? channel_id = null, string? token = null) =>
        AddGuildMemberRoleAsync(guild_id, user_id, role_id, channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_member_role.html">删除频道身份组成员</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="user_id">频道成员的用户 ID。</param>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="channel_id">子频道 ID；指定子频道管理员身份组时必填。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task RemoveGuildMemberRoleAsync(string guild_id, string user_id, string role_id, string? channel_id = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var scope = GuildRoleScope(role_id, channel_id);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members/{PathSegment(user_id, nameof(user_id))}/roles/{PathSegment(role_id, nameof(role_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            scope, token, "删除频道身份组成员", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_member_role.html">删除频道身份组成员</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="RemoveGuildMemberRoleAsync"/>
    public void RemoveGuildMemberRole(string guild_id, string user_id, string role_id, string? channel_id = null, string? token = null) =>
        RemoveGuildMemberRoleAsync(guild_id, user_id, role_id, channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_permissions.html">修改子频道用户权限</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="user_id">频道成员的用户 ID。</param>
    /// <param name="add">授予权限的十进制位图字符串。</param>
    /// <param name="remove">移除权限的十进制位图字符串。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task SetChannelMemberPermissionsAsync(string channel_id, string user_id, string? add = null, string? remove = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildPermissionBits(add, remove);
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/members/{PathSegment(user_id, nameof(user_id))}/permissions";
        return SendNoContentOperationAsync(HttpMethod.Put, endpoint,
            new ChannelPermissionChangeRequest { add = add, remove = remove }, token, "修改子频道用户权限", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_permissions.html">修改子频道用户权限</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="SetChannelMemberPermissionsAsync"/>
    public void SetChannelMemberPermissions(string channel_id, string user_id, string? add = null, string? remove = null, string? token = null) =>
        SetChannelMemberPermissionsAsync(channel_id, user_id, add, remove, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_roles_permissions.html">修改子频道身份组权限</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="add">授予权限的十进制位图字符串。</param>
    /// <param name="remove">移除权限的十进制位图字符串。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task SetChannelRolePermissionsAsync(string channel_id, string role_id, string? add = null, string? remove = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildPermissionBits(add, remove);
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/roles/{PathSegment(role_id, nameof(role_id))}/permissions";
        return SendNoContentOperationAsync(HttpMethod.Put, endpoint,
            new ChannelPermissionChangeRequest { add = add, remove = remove }, token, "修改子频道身份组权限", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_roles_permissions.html">修改子频道身份组权限</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="SetChannelRolePermissionsAsync"/>
    public void SetChannelRolePermissions(string channel_id, string role_id, string? add = null, string? remove = null, string? token = null) =>
        SetChannelRolePermissionsAsync(channel_id, role_id, add, remove, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">发送频道接口授权链接</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="channel_id">子频道 ID；指定子频道管理员身份组时必填。</param>
    /// <param name="path">待申请权限的官方接口路径模板。</param>
    /// <param name="method">待申请接口的 HTTP 方法。</param>
    /// <param name="desc">申请用途说明。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<GuildPermissionDemandResponse> RequestGuildApiPermissionAsync(string guild_id, string channel_id, string path, string method, string desc, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(channel_id)) throw new ArgumentException("必须指定目标子频道。", nameof(channel_id));
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("必须指定申请授权的接口路径。", nameof(path));
        if (string.IsNullOrWhiteSpace(method)) throw new ArgumentException("必须指定接口 HTTP 方法。", nameof(method));
        if (string.IsNullOrWhiteSpace(desc)) throw new ArgumentException("必须说明申请用途。", nameof(desc));
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/api_permission/demand";
        return SendOperationAsync<GuildPermissionDemandResponse>(HttpMethod.Post, endpoint,
            new GuildPermissionDemandRequest { channel_id = channel_id, api_identify = new GuildPermissionTarget { path = path, method = method }, desc = desc }, token, "发送频道接口授权链接");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">发送频道接口授权链接</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="RequestGuildApiPermissionAsync"/>
    public GuildPermissionDemandResponse RequestGuildApiPermission(string guild_id, string channel_id, string path, string method, string desc, string? token = null) =>
        RequestGuildApiPermissionAsync(guild_id, channel_id, path, method, desc, token).GetAwaiter().GetResult();

    /// <summary>身份组创建与更新都要求至少修改一项，展示开关仅取 0 或 1。</summary>
    /// <param name="request">身份组变更对象。</param>
    private static void CheckGuildRoleChange(GuildRoleChangeRequest request)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.name is null && request.color is null && request.hoist is null)
            throw new ArgumentException("至少指定一个身份组字段。", nameof(request));
        if (request.hoist is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(request.hoist));
    }

    /// <summary>子频道管理员（身份组 5）的变更必须定位到具体子频道。</summary>
    /// <param name="role_id">身份组 ID。</param>
    /// <param name="channel_id">可选子频道 ID。</param>
    /// <returns>作用范围；不指定时不发请求体。</returns>
    private static GuildRoleChannelRequest? GuildRoleScope(string role_id, string? channel_id)
    {
        if (channel_id is null && role_id != "5") return null;
        if (string.IsNullOrWhiteSpace(channel_id)) throw new ArgumentException("须指定有效的子频道 ID。", nameof(channel_id));
        return new GuildRoleChannelRequest { channel = new GuildRoleChannelId { id = channel_id } };
    }

    /// <summary>授予和移除权限都使用十进制字符串，至少指定一边才会产生变更。</summary>
    /// <param name="add">新增权限位。</param>
    /// <param name="remove">移除权限位。</param>
    private static void CheckGuildPermissionBits(string? add, string? remove)
    {
        if (add is null && remove is null) throw new ArgumentException("至少指定一组权限位。", nameof(add));
        if (add is not null && !ulong.TryParse(add, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("权限位必须为十进制字符串。", nameof(add));
        if (remove is not null && !ulong.TryParse(remove, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("权限位必须为十进制字符串。", nameof(remove));
    }
}
