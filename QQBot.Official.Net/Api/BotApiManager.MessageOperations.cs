using System.Globalization;
using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">发送一片单聊流式消息</see>。</summary>
    /// <param name="user_openid">单聊用户 OpenID。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<StreamMessageResponse> SendStreamMessageAsync(string user_openid, StreamMessageRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/stream_messages";
        return SendOperationAsync<StreamMessageResponse>(HttpMethod.Post, path, request, token, "发送一片单聊流式消息");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">发送一片单聊流式消息</see>。</summary>
    /// <inheritdoc cref="SendStreamMessageAsync(string, StreamMessageRequest, string)"/>
    public StreamMessageResponse SendStreamMessage(string user_openid, StreamMessageRequest request, string? token = null) =>
        SendStreamMessageAsync(user_openid, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages_message_id.delete.html">撤回单聊消息</see>。</summary>
    /// <param name="user_openid">单聊用户 OpenID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RecallUserMessageAsync(string user_openid, string message_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/messages/{PathSegment(message_id, nameof(message_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "撤回单聊消息", expectedStatus: HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages_message_id.delete.html">撤回单聊消息</see>。</summary>
    /// <inheritdoc cref="RecallUserMessageAsync"/>
    public void RecallUserMessage(string user_openid, string message_id, string? token = null) =>
        RecallUserMessageAsync(user_openid, message_id, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages_message_id.delete.html">撤回群聊消息</see>。</summary>
    /// <param name="group_openid">群 OpenID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RecallGroupMessageAsync(string group_openid, string message_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/messages/{PathSegment(message_id, nameof(message_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "撤回群聊消息", expectedStatus: HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages_message_id.delete.html">撤回群聊消息</see>。</summary>
    /// <inheritdoc cref="RecallGroupMessageAsync"/>
    public void RecallGroupMessage(string group_openid, string message_id, string? token = null) =>
        RecallGroupMessageAsync(group_openid, message_id, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">上传群富媒体或合并已上传分片</see>。</summary>
    /// <param name="group_openid">群 OpenID。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<UploadedConversationMedia> UploadGroupMediaAsync(string group_openid, ConversationMediaRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/files";
        var result = await SendOperationAsync<ConversationMediaResponse>(HttpMethod.Post, path, request, token, "上传群富媒体或合并已上传分片").ConfigureAwait(false);
        if (request.srv_send_msg == true && string.IsNullOrWhiteSpace(result.Id))
            throw new BotApiException("已请求直接发送，但回执没有消息 ID。");
        return new UploadedConversationMedia(result);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">上传群富媒体或合并已上传分片</see>。</summary>
    /// <inheritdoc cref="UploadGroupMediaAsync"/>
    public UploadedConversationMedia UploadGroupMedia(string group_openid, ConversationMediaRequest request, string? token = null) =>
        UploadGroupMediaAsync(group_openid, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_files.post.html">上传单聊富媒体或合并已上传分片</see>。</summary>
    /// <param name="user_openid">单聊用户 OpenID。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<UploadedConversationMedia> UploadUserMediaAsync(string user_openid, ConversationMediaRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/files";
        var result = await SendOperationAsync<ConversationMediaResponse>(HttpMethod.Post, path, request, token, "上传单聊富媒体或合并已上传分片").ConfigureAwait(false);
        if (request.srv_send_msg == true && string.IsNullOrWhiteSpace(result.Id))
            throw new BotApiException("已请求直接发送，但回执没有消息 ID。");
        return new UploadedConversationMedia(result);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_files.post.html">上传单聊富媒体或合并已上传分片</see>。</summary>
    /// <inheritdoc cref="UploadUserMediaAsync"/>
    public UploadedConversationMedia UploadUserMedia(string user_openid, ConversationMediaRequest request, string? token = null) =>
        UploadUserMediaAsync(user_openid, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">申请群富媒体分片清单</see>。</summary>
    /// <param name="group_id">群 OpenID（本端点的路径参数名）。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<MediaUploadPlan> PrepareGroupMediaUploadAsync(string group_id, MediaUploadPrepareRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/groups/{PathSegment(group_id, nameof(group_id))}/upload_prepare";
        if (request.FileBytes > 200L * 1024 * 1024)
            throw new ArgumentOutOfRangeException(nameof(request), "群富媒体预上传不能超过 200 MB。");
        var plan = await SendOperationAsync<MediaUploadPlanResponse>(HttpMethod.Post, path, request, token, "申请群富媒体分片清单").ConfigureAwait(false);
        if (!plan.CoversFile(request.FileBytes)) throw new BotApiException("分片清单不能完整覆盖本次申请的文件。");
        return new MediaUploadPlan(plan);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">申请群富媒体分片清单</see>。</summary>
    /// <inheritdoc cref="PrepareGroupMediaUploadAsync"/>
    public MediaUploadPlan PrepareGroupMediaUpload(string group_id, MediaUploadPrepareRequest request, string? token = null) =>
        PrepareGroupMediaUploadAsync(group_id, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html">确认群富媒体的一片已上传</see>。</summary>
    /// <param name="group_id">群 OpenID（本端点的路径参数名）。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task FinishGroupMediaPartAsync(string group_id, MediaUploadPartFinishRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/groups/{PathSegment(group_id, nameof(group_id))}/upload_part_finish";
        return SendNoContentOperationAsync(HttpMethod.Post, path, request, token, "确认群富媒体的一片已上传");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html">确认群富媒体的一片已上传</see>。</summary>
    /// <inheritdoc cref="FinishGroupMediaPartAsync"/>
    public void FinishGroupMediaPart(string group_id, MediaUploadPartFinishRequest request, string? token = null) =>
        FinishGroupMediaPartAsync(group_id, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_prepare.post.html">申请单聊富媒体分片清单</see>。</summary>
    /// <param name="user_id">单聊用户 OpenID（本端点的路径参数名）。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<MediaUploadPlan> PrepareUserMediaUploadAsync(string user_id, MediaUploadPrepareRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/users/{PathSegment(user_id, nameof(user_id))}/upload_prepare";
        var plan = await SendOperationAsync<MediaUploadPlanResponse>(HttpMethod.Post, path, request, token, "申请单聊富媒体分片清单").ConfigureAwait(false);
        if (!plan.CoversFile(request.FileBytes)) throw new BotApiException("分片清单不能完整覆盖本次申请的文件。");
        return new MediaUploadPlan(plan);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_prepare.post.html">申请单聊富媒体分片清单</see>。</summary>
    /// <inheritdoc cref="PrepareUserMediaUploadAsync"/>
    public MediaUploadPlan PrepareUserMediaUpload(string user_id, MediaUploadPrepareRequest request, string? token = null) =>
        PrepareUserMediaUploadAsync(user_id, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_part_finish.post.html">确认单聊富媒体的一片已上传</see>。</summary>
    /// <param name="user_id">单聊用户 OpenID（本端点的路径参数名）。</param>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task FinishUserMediaPartAsync(string user_id, MediaUploadPartFinishRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = $"/v2/users/{PathSegment(user_id, nameof(user_id))}/upload_part_finish";
        return SendNoContentOperationAsync(HttpMethod.Post, path, request, token, "确认单聊富媒体的一片已上传");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_part_finish.post.html">确认单聊富媒体的一片已上传</see>。</summary>
    /// <inheritdoc cref="FinishUserMediaPartAsync"/>
    public void FinishUserMediaPart(string user_id, MediaUploadPartFinishRequest request, string? token = null) =>
        FinishUserMediaPartAsync(user_id, request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/interactions_interaction_id.put.html">响应互动事件</see>。</summary>
    /// <param name="interaction_id">互动事件体 d.id（不带事件名前缀）。</param>
    /// <param name="code">操作结果：0 成功、1 失败、2 频繁、3 重复、4 无权限、5 仅管理员。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RespondToInteractionAsync(string interaction_id, int code, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (interaction_id is null || interaction_id.StartsWith("INTERACTION_CREATE:", StringComparison.Ordinal))
            throw new ArgumentException("需要互动事件体的 ID，不是信封事件 ID。", nameof(interaction_id));
        var path = $"/interactions/{PathSegment(interaction_id, nameof(interaction_id))}";
        return SendNoContentOperationAsync(HttpMethod.Put, path, new InteractionAnswerRequest(code), token, "响应互动事件");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/interactions_interaction_id.put.html">响应互动事件</see>。</summary>
    /// <inheritdoc cref="RespondToInteractionAsync"/>
    public void RespondToInteraction(string interaction_id, int code, string? token = null) =>
        RespondToInteractionAsync(interaction_id, code, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/recall.html">撤回子频道消息</see>。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="hidetip">可选，是否隐藏撤回小灰条；省略时使用腾讯默认值。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RecallChannelMessageAsync(string channel_id, string message_id, bool? hidetip = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = WithQuery($"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages/{PathSegment(message_id, nameof(message_id))}", ("hidetip", hidetip?.ToString().ToLowerInvariant()));
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "撤回子频道消息", expectedStatus: HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/recall.html">撤回子频道消息</see>。</summary>
    /// <inheritdoc cref="RecallChannelMessageAsync"/>
    public void RecallChannelMessage(string channel_id, string message_id, bool? hidetip = null, string? token = null) =>
        RecallChannelMessageAsync(channel_id, message_id, hidetip, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#创建私信会话">创建频道私信会话</see>。</summary>
    /// <param name="recipient_id">接收者 ID。</param>
    /// <param name="source_guild_id">双方共同的来源频道 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<DirectMessageSessionResponse> CreateDirectMessageSessionAsync(string recipient_id, string source_guild_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/users/@me/dms";
        return SendOperationAsync<DirectMessageSessionResponse>(HttpMethod.Post, path, new CreateDmSessionRequest(recipient_id, source_guild_id), token, "创建频道私信会话");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#创建私信会话">创建频道私信会话</see>。</summary>
    /// <inheritdoc cref="CreateDirectMessageSessionAsync"/>
    public DirectMessageSessionResponse CreateDirectMessageSession(string recipient_id, string source_guild_id, string? token = null) =>
        CreateDirectMessageSessionAsync(recipient_id, source_guild_id, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#撤回私信">撤回频道私信</see>。</summary>
    /// <param name="guild_id">已建立的私信会话 ID，不是来源频道 ID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="hidetip">可选，是否隐藏撤回小灰条；省略时使用腾讯默认值。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RecallDirectMessageAsync(string guild_id, string message_id, bool? hidetip = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = WithQuery($"/dms/{PathSegment(guild_id, nameof(guild_id))}/messages/{PathSegment(message_id, nameof(message_id))}", ("hidetip", hidetip?.ToString().ToLowerInvariant()));
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "撤回频道私信", expectedStatus: HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#撤回私信">撤回频道私信</see>。</summary>
    /// <inheritdoc cref="RecallDirectMessageAsync"/>
    public void RecallDirectMessage(string guild_id, string message_id, bool? hidetip = null, string? token = null) =>
        RecallDirectMessageAsync(guild_id, message_id, hidetip, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#机器人发表表情表态">机器人发表表情表态</see>。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="type">表情类型（官方 EmojiType）。</param>
    /// <param name="id">官方表情 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task AddMessageReactionAsync(string channel_id, string message_id, int type, string id, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (type < 0) throw new ArgumentOutOfRangeException(nameof(type));
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages/{PathSegment(message_id, nameof(message_id))}/reactions/{type.ToString(CultureInfo.InvariantCulture)}/{PathSegment(id, nameof(id))}";
        return SendNoContentOperationAsync(HttpMethod.Put, path, null, token, "机器人发表表情表态", expectedStatus: HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#机器人发表表情表态">机器人发表表情表态</see>。</summary>
    /// <inheritdoc cref="AddMessageReactionAsync"/>
    public void AddMessageReaction(string channel_id, string message_id, int type, string id, string? token = null) =>
        AddMessageReactionAsync(channel_id, message_id, type, id, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#删除机器人发表的表情表态">删除机器人表情表态</see>。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">被操作的消息 ID。</param>
    /// <param name="type">表情类型（官方 EmojiType）。</param>
    /// <param name="id">官方表情 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task RemoveMessageReactionAsync(string channel_id, string message_id, int type, string id, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (type < 0) throw new ArgumentOutOfRangeException(nameof(type));
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages/{PathSegment(message_id, nameof(message_id))}/reactions/{type.ToString(CultureInfo.InvariantCulture)}/{PathSegment(id, nameof(id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "删除机器人表情表态", expectedStatus: HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#删除机器人发表的表情表态">删除机器人表情表态</see>。</summary>
    /// <inheritdoc cref="RemoveMessageReactionAsync"/>
    public void RemoveMessageReaction(string channel_id, string message_id, int type, string id, string? token = null) =>
        RemoveMessageReactionAsync(channel_id, message_id, type, id, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传">申请素材图片上传</see>。</summary>
    /// <param name="request">已按本端点协议设置的请求；本次只发送一个请求体。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<MaterialImageUpload> PrepareMaterialImageUploadAsync(PrepareMaterialImageRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        var path = "/v2/media-images/prepare";
        var result = await SendOperationAsync<PrepareMaterialImageResponse>(HttpMethod.Post, path, request, token, "申请素材图片上传").ConfigureAwait(false);
        return new MaterialImageUpload(result, request.content_type);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传">申请素材图片上传</see>。</summary>
    /// <inheritdoc cref="PrepareMaterialImageUploadAsync"/>
    public MaterialImageUpload PrepareMaterialImageUpload(PrepareMaterialImageRequest request, string? token = null) =>
        PrepareMaterialImageUploadAsync(request, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传">完成素材图片上传</see>。</summary>
    /// <param name="upload_id">申请素材图片时取得的上传任务 ID。</param>
    /// <param name="md5">直传响应中去除引号的 ETag（32 位十六进制）。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求及其具名回执通过校验后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public async Task<MaterialImageResult> CompleteMaterialImageUploadAsync(string upload_id, string md5, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/media-images/complete";
        var result = await SendOperationAsync<CompleteMaterialImageResponse>(HttpMethod.Post, path, new CompleteMaterialImageRequest(upload_id, md5), token, "完成素材图片上传").ConfigureAwait(false);
        return new MaterialImageResult(result);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传">完成素材图片上传</see>。</summary>
    /// <inheritdoc cref="CompleteMaterialImageUploadAsync"/>
    public MaterialImageResult CompleteMaterialImageUpload(string upload_id, string md5, string? token = null) =>
        CompleteMaterialImageUploadAsync(upload_id, md5, token).GetAwaiter().GetResult();

    /// <summary>向所属客户端的腾讯端点<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#删除图片">删除素材图片</see>。</summary>
    /// <param name="image_id">素材图片 ID。</param>
    /// <param name="token">本次原始令牌；空白时用本客户端凭据换取一次。</param>
    /// <returns>请求得到平台成功确认后完成的任务；不重试，不启动后台工作，不接收外部取消信号。</returns>
    /// <exception cref="ArgumentException">业务参数无效，未发出请求。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换未通过。</exception>
    /// <exception cref="BotApiException">请求失败或回执不符合成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task DeleteMaterialImageAsync(string image_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/media-images/{PathSegment(image_id, nameof(image_id))}/delete";
        return SendOperationAsync<DeletedMaterialImageResponse>(HttpMethod.Delete, path, null, token, "删除素材图片", expectedStatus: HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#删除图片">删除素材图片</see>。</summary>
    /// <inheritdoc cref="DeleteMaterialImageAsync"/>
    public void DeleteMaterialImage(string image_id, string? token = null) =>
        DeleteMaterialImageAsync(image_id, token).GetAwaiter().GetResult();
}
