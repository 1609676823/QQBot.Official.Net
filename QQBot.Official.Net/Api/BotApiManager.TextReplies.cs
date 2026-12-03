using System.Net.Http;
using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary>向本次来信所在会话发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">用户单聊文本回复</see>，不创建会话，不自动回复或重试。</summary>
    /// <param name="user_openid">入站消息发送者的用户 OpenID。</param>
    /// <param name="msg_id">被回复消息的 d.id，不是事件 ID 或网关序号。</param>
    /// <param name="content">非空白的普通文本，保留原样。</param>
    /// <param name="msg_seq">同一 msg_id 的回复序号，默认 1；再次回复须由调用方选用不同的正整数。</param>
    /// <param name="token">可选原始访问令牌；省略或空白时用本客户端的凭据单独换取一次。</param>
    /// <returns>HTTP 和业务校验通过且回执包含发送消息 ID 时完成；不接收取消参数，结果无需释放。</returns>
    /// <exception cref="ArgumentException">会话标识无效、被回复的消息 ID 或文本为空白。</exception>
    /// <exception cref="ArgumentOutOfRangeException">msg_seq 小于 1；未发送请求。</exception>
    /// <exception cref="ObjectDisposedException">客户端正在释放或已释放。</exception>
    /// <exception cref="BotAuthenticationException">换取令牌失败，未发送回复。</exception>
    /// <exception cref="BotApiException">无法发送、平台拒绝或未收到有效的消息回执。</exception>
    public async Task<QQTextReplyResponse> ReplyToUserAsync(string user_openid, string msg_id, string content, int msg_seq = 1, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/messages";
        ValidateTextReply(msg_id, content);
        if (msg_seq < 1) throw new ArgumentOutOfRangeException(nameof(msg_seq));
        var reply = new QQTextReplyRequest(msg_id, content, msg_seq);
        return await SendOperationAsync<QQTextReplyResponse>(HttpMethod.Post, path, reply, token, "发送文本回复").ConfigureAwait(false);
    }

    /// <summary>同步发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">用户单聊文本回复</see>。</summary>
    /// <inheritdoc cref="ReplyToUserAsync(string, string, string, int, string)"/>
    public QQTextReplyResponse ReplyToUser(string user_openid, string msg_id, string content, int msg_seq = 1, string? token = null) =>
        ReplyToUserAsync(user_openid, msg_id, content, msg_seq, token).GetAwaiter().GetResult();

    /// <summary>向本次来信所在会话发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">QQ 群文本回复</see>，不创建会话，不自动回复或重试。</summary>
    /// <param name="group_openid">入站群 @ 消息的群 OpenID。</param>
    /// <param name="msg_id">被回复消息的 d.id，不是事件 ID 或网关序号。</param>
    /// <param name="content">非空白的普通文本，保留原样。</param>
    /// <param name="msg_seq">同一 msg_id 的回复序号，默认 1；再次回复须由调用方选用不同的正整数。</param>
    /// <param name="token">可选原始访问令牌；省略或空白时用本客户端的凭据单独换取一次。</param>
    /// <returns>HTTP 和业务校验通过且回执包含发送消息 ID 时完成；不接收取消参数，结果无需释放。</returns>
    /// <exception cref="ArgumentException">会话标识无效、被回复的消息 ID 或文本为空白。</exception>
    /// <exception cref="ArgumentOutOfRangeException">msg_seq 小于 1；未发送请求。</exception>
    /// <exception cref="ObjectDisposedException">客户端正在释放或已释放。</exception>
    /// <exception cref="BotAuthenticationException">换取令牌失败，未发送回复。</exception>
    /// <exception cref="BotApiException">无法发送、平台拒绝或未收到有效的消息回执。</exception>
    public async Task<QQTextReplyResponse> ReplyToGroupAsync(string group_openid, string msg_id, string content, int msg_seq = 1, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/messages";
        ValidateTextReply(msg_id, content);
        if (msg_seq < 1) throw new ArgumentOutOfRangeException(nameof(msg_seq));
        var reply = new QQTextReplyRequest(msg_id, content, msg_seq);
        return await SendOperationAsync<QQTextReplyResponse>(HttpMethod.Post, path, reply, token, "发送文本回复").ConfigureAwait(false);
    }

    /// <summary>同步发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">QQ 群文本回复</see>。</summary>
    /// <inheritdoc cref="ReplyToGroupAsync(string, string, string, int, string)"/>
    public QQTextReplyResponse ReplyToGroup(string group_openid, string msg_id, string content, int msg_seq = 1, string? token = null) =>
        ReplyToGroupAsync(group_openid, msg_id, content, msg_seq, token).GetAwaiter().GetResult();

    /// <summary>向本次来信所在会话发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道文本回复</see>，不创建会话，不自动回复或重试。</summary>
    /// <param name="channel_id">入站消息所在的子频道 ID。</param>
    /// <param name="msg_id">被回复消息的 d.id，不是事件 ID 或网关序号。</param>
    /// <param name="content">非空白的普通文本，保留原样。</param>
    /// <param name="token">可选原始访问令牌；省略或空白时用本客户端的凭据单独换取一次。</param>
    /// <returns>HTTP 和业务校验通过且回执包含发送消息 ID 时完成；不接收取消参数，结果无需释放。</returns>
    /// <exception cref="ArgumentException">会话标识无效、被回复的消息 ID 或文本为空白。</exception>
    /// <exception cref="ObjectDisposedException">客户端正在释放或已释放。</exception>
    /// <exception cref="BotAuthenticationException">换取令牌失败，未发送回复。</exception>
    /// <exception cref="BotApiException">无法发送、平台拒绝或未收到有效的消息回执。</exception>
    public async Task<ChannelTextReplyResponse> ReplyToChannelAsync(string channel_id, string msg_id, string content, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages";
        ValidateTextReply(msg_id, content);
        var reply = new ChannelTextReplyRequest(msg_id, content);
        return await SendOperationAsync<ChannelTextReplyResponse>(HttpMethod.Post, path, reply, token, "发送文本回复").ConfigureAwait(false);
    }

    /// <summary>同步发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道文本回复</see>。</summary>
    /// <inheritdoc cref="ReplyToChannelAsync(string, string, string, string)"/>
    public ChannelTextReplyResponse ReplyToChannel(string channel_id, string msg_id, string content, string? token = null) =>
        ReplyToChannelAsync(channel_id, msg_id, content, token).GetAwaiter().GetResult();

    /// <summary>向本次来信所在会话发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信文本回复</see>，不创建会话，不自动回复或重试。</summary>
    /// <param name="guild_id">入站私信的会话频道 ID，不是源频道 ID。</param>
    /// <param name="msg_id">被回复消息的 d.id，不是事件 ID 或网关序号。</param>
    /// <param name="content">非空白的普通文本，保留原样。</param>
    /// <param name="token">可选原始访问令牌；省略或空白时用本客户端的凭据单独换取一次。</param>
    /// <returns>HTTP 和业务校验通过且回执包含发送消息 ID 时完成；不接收取消参数，结果无需释放。</returns>
    /// <exception cref="ArgumentException">会话标识无效、被回复的消息 ID 或文本为空白。</exception>
    /// <exception cref="ObjectDisposedException">客户端正在释放或已释放。</exception>
    /// <exception cref="BotAuthenticationException">换取令牌失败，未发送回复。</exception>
    /// <exception cref="BotApiException">无法发送、平台拒绝或未收到有效的消息回执。</exception>
    public async Task<ChannelTextReplyResponse> ReplyToDirectMessageAsync(string guild_id, string msg_id, string content, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/dms/{PathSegment(guild_id, nameof(guild_id))}/messages";
        ValidateTextReply(msg_id, content);
        var reply = new ChannelTextReplyRequest(msg_id, content);
        return await SendOperationAsync<ChannelTextReplyResponse>(HttpMethod.Post, path, reply, token, "发送文本回复").ConfigureAwait(false);
    }

    /// <summary>同步发送一条<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信文本回复</see>。</summary>
    /// <inheritdoc cref="ReplyToDirectMessageAsync(string, string, string, string)"/>
    public ChannelTextReplyResponse ReplyToDirectMessage(string guild_id, string msg_id, string content, string? token = null) =>
        ReplyToDirectMessageAsync(guild_id, msg_id, content, token).GetAwaiter().GetResult();

    /// <summary>验证被动文本回复的公共参数，不修改正文，也不根据消息猜测收件人。</summary>
    /// <param name="msg_id">原消息 ID。</param>
    /// <param name="content">准备发送的文本。</param>
    private static void ValidateTextReply(string msg_id, string content)
    {
        if (string.IsNullOrWhiteSpace(msg_id)) throw new ArgumentException("被回复的消息 ID 不能为空白。", nameof(msg_id));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("回复文本不能为空白。", nameof(content));
    }

}
