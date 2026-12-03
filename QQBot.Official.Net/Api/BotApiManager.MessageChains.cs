using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary>将有序内容按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">QQ 单聊发送协议</see>编码为一次业务请求；保留原文本及 DTO 入口。</summary>
    /// <param name="user_openid">当前 QQ 单聊的目标标识。</param>
    /// <param name="msg_id">原消息 ID；主动或按事件回复时传 null。</param>
    /// <param name="segments">一条消息的有序段，支持 List、数组、MessageChain，不是发送队列。</param>
    /// <param name="format">可显式选择格式；省略时使用链的设置，普通 List 默认 Auto。</param>
    /// <param name="event_id">被回复事件的信封 ID，不能与 msg_id 同时填写。</param>
    /// <param name="msg_seq">同一来信的回复序号；由调用者分配，不自动递增。</param>
    /// <param name="is_wakeup">仅单聊：主动互动召回，不与消息或事件回复混用。</param>
    /// <param name="token">原始令牌；省略或空白时为本次请求换取一次。</param>
    /// <returns>本次业务请求的回执；不自动拆发、重试或打开网关。不接受外部取消参数，调用者无需释放传输。</returns>
    /// <exception cref="ArgumentException">参数或内容组合无效；未发送请求。</exception>
    /// <exception cref="NotSupportedException">所选场景不支持指定的内容或组合。</exception>
    /// <exception cref="BotAuthenticationException">本次换取凭证失败。</exception>
    /// <exception cref="BotApiException">平台拒绝或回执无效。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放。</exception>
    public Task<QQTextReplyResponse> ReplyToUserAsync(string user_openid, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, int? msg_seq = null, bool? is_wakeup = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        ValidateReplyContext(msg_id, event_id);
        var representation = SelectMessageFormat(segments, format);
        var message = MessageChainCompiler.ToQQ(segments, representation, singleChat: true, deferKeyboardValidation: true);
        message.msg_id = msg_id;
        message.event_id = event_id;
        message.msg_seq = msg_seq;
        message.is_wakeup = is_wakeup;
        return ReplyToUserAsync(user_openid, message, token);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">QQ 单聊发送协议</see>的同一结果。</summary>
    /// <inheritdoc cref="ReplyToUserAsync(string, string, IReadOnlyList{MessageSegment}, MessageFormat?, string, int?, bool?, string)"/>
    public QQTextReplyResponse ReplyToUser(string user_openid, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, int? msg_seq = null, bool? is_wakeup = null, string? token = null) =>
        ReplyToUserAsync(user_openid, msg_id, segments, format, event_id, msg_seq, is_wakeup, token).GetAwaiter().GetResult();

    /// <summary>将有序内容按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">QQ群聊发送协议</see>编码为一次业务请求；保留原文本及 DTO 入口。</summary>
    /// <param name="group_openid">当前 QQ 群聊的目标标识。</param>
    /// <param name="msg_id">原消息 ID；主动或按事件回复时传 null。</param>
    /// <param name="segments">一条消息的有序段，支持 List、数组、MessageChain，不是发送队列。</param>
    /// <param name="format">可显式选择格式；省略时使用链的设置，普通 List 默认 Auto。</param>
    /// <param name="event_id">被回复事件的信封 ID，不能与 msg_id 同时填写。</param>
    /// <param name="msg_seq">同一来信的回复序号；由调用者分配，不自动递增。</param>
    /// <param name="token">原始令牌；省略或空白时为本次请求换取一次。</param>
    /// <returns>本次业务请求的回执；不自动拆发、重试或打开网关。不接受外部取消参数，调用者无需释放传输。</returns>
    /// <exception cref="ArgumentException">参数或内容组合无效；未发送请求。</exception>
    /// <exception cref="NotSupportedException">所选场景不支持指定的内容或组合。</exception>
    /// <exception cref="BotAuthenticationException">本次换取凭证失败。</exception>
    /// <exception cref="BotApiException">平台拒绝或回执无效。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放。</exception>
    public Task<QQTextReplyResponse> ReplyToGroupAsync(string group_openid, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, int? msg_seq = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        ValidateReplyContext(msg_id, event_id);
        var representation = SelectMessageFormat(segments, format);
        var message = MessageChainCompiler.ToQQ(segments, representation, singleChat: false, deferKeyboardValidation: true);
        message.msg_id = msg_id;
        message.event_id = event_id;
        message.msg_seq = msg_seq;
        return ReplyToGroupAsync(group_openid, message, token);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">QQ群聊发送协议</see>的同一结果。</summary>
    /// <inheritdoc cref="ReplyToGroupAsync(string, string, IReadOnlyList{MessageSegment}, MessageFormat?, string, int?, string)"/>
    public QQTextReplyResponse ReplyToGroup(string group_openid, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, int? msg_seq = null, string? token = null) =>
        ReplyToGroupAsync(group_openid, msg_id, segments, format, event_id, msg_seq, token).GetAwaiter().GetResult();

    /// <summary>将有序内容按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道发送协议</see>编码为一次业务请求；保留原文本及 DTO 入口。</summary>
    /// <param name="channel_id">当前文字子频道的目标标识。</param>
    /// <param name="msg_id">原消息 ID；主动或按事件回复时传 null。</param>
    /// <param name="segments">一条消息的有序段，支持 List、数组、MessageChain，不是发送队列。</param>
    /// <param name="format">可显式选择格式；省略时使用链的设置，普通 List 默认 Auto。</param>
    /// <param name="event_id">被回复事件的信封 ID，不能与 msg_id 同时填写。</param>
    /// <param name="token">原始令牌；省略或空白时为本次请求换取一次。</param>
    /// <returns>本次业务请求的回执；不自动拆发、重试或打开网关。不接受外部取消参数，调用者无需释放传输。</returns>
    /// <exception cref="ArgumentException">参数或内容组合无效；未发送请求。</exception>
    /// <exception cref="NotSupportedException">所选场景不支持指定的内容或组合。</exception>
    /// <exception cref="BotAuthenticationException">本次换取凭证失败。</exception>
    /// <exception cref="BotApiException">平台拒绝或回执无效。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放。</exception>
    public Task<MessageSendResponse> ReplyToChannelAsync(string channel_id, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        ValidateReplyContext(msg_id, event_id);
        var representation = SelectMessageFormat(segments, format);
        var message = MessageChainCompiler.ToChannel(segments, representation, directMessage: false, out var fileImage, deferKeyboardValidation: true);
        message.msg_id = msg_id;
        message.event_id = event_id;
        return ReplyToChannelAsync(channel_id, message, fileImage, token);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道发送协议</see>的同一结果。</summary>
    /// <inheritdoc cref="ReplyToChannelAsync(string, string, IReadOnlyList{MessageSegment}, MessageFormat?, string, string)"/>
    public MessageSendResponse ReplyToChannel(string channel_id, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, string? token = null) =>
        ReplyToChannelAsync(channel_id, msg_id, segments, format, event_id, token).GetAwaiter().GetResult();

    /// <summary>将有序内容按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信发送协议</see>编码为一次业务请求；保留原文本及 DTO 入口。</summary>
    /// <param name="guild_id">当前频道私信的目标标识。</param>
    /// <param name="msg_id">原消息 ID；主动或按事件回复时传 null。</param>
    /// <param name="segments">一条消息的有序段，支持 List、数组、MessageChain，不是发送队列。</param>
    /// <param name="format">可显式选择格式；省略时使用链的设置，普通 List 默认 Auto。</param>
    /// <param name="event_id">被回复事件的信封 ID，不能与 msg_id 同时填写。</param>
    /// <param name="token">原始令牌；省略或空白时为本次请求换取一次。</param>
    /// <returns>本次业务请求的回执；不自动拆发、重试或打开网关。不接受外部取消参数，调用者无需释放传输。</returns>
    /// <exception cref="ArgumentException">参数或内容组合无效；未发送请求。</exception>
    /// <exception cref="NotSupportedException">所选场景不支持指定的内容或组合。</exception>
    /// <exception cref="BotAuthenticationException">本次换取凭证失败。</exception>
    /// <exception cref="BotApiException">平台拒绝或回执无效。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放。</exception>
    public Task<MessageSendResponse> ReplyToDirectMessageAsync(string guild_id, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        ValidateReplyContext(msg_id, event_id);
        var representation = SelectMessageFormat(segments, format);
        var message = MessageChainCompiler.ToChannel(segments, representation, directMessage: true, out _);
        message.msg_id = msg_id;
        message.event_id = event_id;
        return ReplyToDirectMessageAsync(guild_id, message, token);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信发送协议</see>的同一结果。</summary>
    /// <inheritdoc cref="ReplyToDirectMessageAsync(string, string, IReadOnlyList{MessageSegment}, MessageFormat?, string, string)"/>
    public MessageSendResponse ReplyToDirectMessage(string guild_id, string? msg_id, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, string? event_id = null, string? token = null) =>
        ReplyToDirectMessageAsync(guild_id, msg_id, segments, format, event_id, token).GetAwaiter().GetResult();

    /// <summary>将有序内容按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">单聊流式消息（一个分片）</see>编码为一次业务请求；也可以直接使用流式请求 DTO。</summary>
    /// <param name="user_openid">单聊用户 OpenID。</param>
    /// <param name="segments">一条消息的有序段，支持 List、数组、MessageChain，不是发送队列。</param>
    /// <param name="format">可显式选择格式；省略时使用链的设置，普通 List 默认 Auto。</param>
    /// <param name="index">当前分片序号，从零开始。</param>
    /// <param name="stream_msg_id">继续先前流时使用的 ID。</param>
    /// <param name="input_mode">append 追加，replace 替换。</param>
    /// <param name="input_state">1 生成中，10 结束。</param>
    /// <param name="msg_id">用于被动回复的消息 ID。</param>
    /// <param name="event_id">被回复事件的信封 ID，不能与 msg_id 同时填写。</param>
    /// <param name="msg_seq">同一来信的回复序号；由调用者分配，不自动递增。</param>
    /// <param name="is_wakeup">流式消息的召回标记；msg_id 与 event_id 仍然二选一。</param>
    /// <param name="token">原始令牌；省略或空白时为本次请求换取一次。</param>
    /// <returns>本次业务请求的回执；不自动拆发、重试或打开网关。不接受外部取消参数，调用者无需释放传输。</returns>
    /// <exception cref="ArgumentException">参数或内容组合无效；未发送请求。</exception>
    /// <exception cref="NotSupportedException">所选场景不支持指定的内容或组合。</exception>
    /// <exception cref="BotAuthenticationException">本次换取凭证失败。</exception>
    /// <exception cref="BotApiException">平台拒绝或回执无效。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放。</exception>
    public Task<StreamMessageResponse> SendStreamMessageAsync(string user_openid, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, int? index = null, string? stream_msg_id = null, string? input_mode = null, int? input_state = null, string? msg_id = null, string? event_id = null, int? msg_seq = null, bool? is_wakeup = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        ValidateReplyContext(msg_id, event_id);
        if (msg_seq < 1) throw new ArgumentOutOfRangeException(nameof(msg_seq));
        var representation = SelectMessageFormat(segments, format);
        string? content = null;
        string? contentType = null;
        if (segments.Count != 0 || input_state != 10)
        {
            var body = MessageChainCompiler.ToQQ(segments, representation, singleChat: true);
            if (body.keyboard != null || body.message_reference != null ||
                body.msg_type != 0 && (body.msg_type != 2 || body.markdown?.content == null ||
                    body.markdown.template_id != null || body.markdown.custom_template_id != null ||
                    body.markdown.@params != null || body.markdown.force_verify_image_resource.HasValue))
                throw new NotSupportedException("流式分片只能携带 text 或原生 markdown，不能携带模板、附件或键盘。");
            contentType = body.msg_type == 2 ? "markdown" : "text";
            content = body.msg_type == 2 ? body.markdown!.content : body.content;
        }
        var request = new StreamMessageRequest(content, index, stream_msg_id, input_mode, input_state, contentType,
            event_id, msg_id, msg_seq, is_wakeup);
        return SendStreamMessageAsync(user_openid, request, token);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">单聊流式消息（一个分片）</see>的同一结果。</summary>
    /// <inheritdoc cref="SendStreamMessageAsync(string, IReadOnlyList{MessageSegment}, MessageFormat?, int?, string, string, int?, string, string, int?, bool?, string)"/>
    public StreamMessageResponse SendStreamMessage(string user_openid, IReadOnlyList<MessageSegment> segments, MessageFormat? format = null, int? index = null, string? stream_msg_id = null, string? input_mode = null, int? input_state = null, string? msg_id = null, string? event_id = null, int? msg_seq = null, bool? is_wakeup = null, string? token = null) =>
        SendStreamMessageAsync(user_openid, segments, format, index, stream_msg_id, input_mode, input_state, msg_id, event_id, msg_seq, is_wakeup, token).GetAwaiter().GetResult();

    /// <summary>选择整条消息的表示方式。即使链以 IReadOnlyList 类型传入，也不会丢失建链时的格式。</summary>
    /// <param name="segments">本次消息的段集合。</param>
    /// <param name="format">显式格式，优先于链自身的默认值。</param>
    /// <returns>已校验的格式。</returns>
    private static MessageFormat SelectMessageFormat(IReadOnlyList<MessageSegment> segments, MessageFormat? format)
    {
        if (segments is null) throw new ArgumentNullException(nameof(segments));
        var selected = format ?? (segments as MessageChain)?.Format ?? MessageFormat.Auto;
        if (selected is not (MessageFormat.Auto or MessageFormat.Text or MessageFormat.Markdown))
            throw new ArgumentOutOfRangeException(nameof(format));
        return selected;
    }
}
