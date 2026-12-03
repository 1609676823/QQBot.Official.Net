using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Operations;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.patch.html">修改子频道</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="request">按官方字段填写本次操作的请求。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ChannelResponse> UpdateChannelAsync(string channel_id, ChannelUpdateRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.name is null && request.position is null && request.parent_id is null && request.private_type is null && request.speak_permission is null)
            throw new ArgumentException("至少指定一个待修改的子频道字段。", nameof(request));
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}";
        return SendOperationAsync<ChannelResponse>(new HttpMethod("PATCH"), endpoint,
            request, token, "修改子频道");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.patch.html">修改子频道</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="UpdateChannelAsync"/>
    public ChannelResponse UpdateChannel(string channel_id, ChannelUpdateRequest request, string? token = null) =>
        UpdateChannelAsync(channel_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.delete.html">删除子频道</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task DeleteChannelAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除子频道", HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.delete.html">删除子频道</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="DeleteChannelAsync"/>
    public void DeleteChannel(string channel_id, string? token = null) =>
        DeleteChannelAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.post.html">创建子频道</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="request">按官方字段填写本次操作的请求。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ChannelResponse> CreateChannelAsync(string guild_id, ChannelCreateRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.type == 4 && request.position < 2) throw new ArgumentOutOfRangeException(nameof(request.position));
        if (request.private_user_ids is not null && request.private_user_ids.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("私密成员 ID 不得为空。", nameof(request.private_user_ids));
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/channels";
        return SendOperationAsync<ChannelResponse>(HttpMethod.Post, endpoint,
            request, token, "创建子频道");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.post.html">创建子频道</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="CreateChannelAsync"/>
    public ChannelResponse CreateChannel(string guild_id, ChannelCreateRequest request, string? token = null) =>
        CreateChannelAsync(guild_id, request, token).GetAwaiter().GetResult();
}
