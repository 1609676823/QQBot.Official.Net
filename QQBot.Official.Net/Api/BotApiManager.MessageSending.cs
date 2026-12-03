using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">单聊发送协议</see>发送一次消息；由请求中的 msg_id 或 event_id 区分被动和主动发送。</summary>
    /// <param name="user_openid">当前单聊会话的目标标识，不从其他连接推断。</param>
    /// <param name="message">按此端点允许的字段构造的发送请求。</param>
    /// <param name="token">可选原始访问令牌，省略时本次独立交换。</param>
    /// <returns>返回平台确认的新消息 ID 及可选的引用信息；不自动重试，无需调用者释放传输。</returns>
    /// <exception cref="ArgumentException">目标标识、请求内容或回复上下文不合法；不会发起 HTTP 请求。</exception>
    /// <exception cref="BotAuthenticationException">无法获取本次凭证。</exception>
    /// <exception cref="BotApiException">HTTP 或平台拒绝、回执形状不正确。</exception>
    public async Task<QQTextReplyResponse> ReplyToUserAsync(string user_openid, QQMessageRequest message, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/users/{PathSegment(user_openid, nameof(user_openid))}/messages";
        ValidateQQMessage(message, singleChat: true);
        return await SendOperationAsync<QQTextReplyResponse>(HttpMethod.Post, path, message, token, "发送单聊消息").ConfigureAwait(false);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">单聊消息</see>的处理结果。</summary>
    /// <inheritdoc cref="ReplyToUserAsync(string, QQMessageRequest, string)"/>
    public QQTextReplyResponse ReplyToUser(string user_openid, QQMessageRequest message, string? token = null) =>
        ReplyToUserAsync(user_openid, message, token).GetAwaiter().GetResult();

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">群发送协议</see>发送一次消息；由请求中的 msg_id 或 event_id 区分被动和主动发送。</summary>
    /// <param name="group_openid">当前群会话的目标标识，不从其他连接推断。</param>
    /// <param name="message">按此端点允许的字段构造的发送请求。</param>
    /// <param name="token">可选原始访问令牌，省略时本次独立交换。</param>
    /// <returns>返回平台确认的新消息 ID 及可选的引用信息；不自动重试，无需调用者释放传输。</returns>
    /// <exception cref="ArgumentException">目标标识、请求内容或回复上下文不合法；不会发起 HTTP 请求。</exception>
    /// <exception cref="BotAuthenticationException">无法获取本次凭证。</exception>
    /// <exception cref="BotApiException">HTTP 或平台拒绝、回执形状不正确。</exception>
    public async Task<QQTextReplyResponse> ReplyToGroupAsync(string group_openid, QQMessageRequest message, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/groups/{PathSegment(group_openid, nameof(group_openid))}/messages";
        ValidateQQMessage(message, singleChat: false);
        return await SendOperationAsync<QQTextReplyResponse>(HttpMethod.Post, path, message, token, "发送群消息").ConfigureAwait(false);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">群消息</see>的处理结果。</summary>
    /// <inheritdoc cref="ReplyToGroupAsync(string, QQMessageRequest, string)"/>
    public QQTextReplyResponse ReplyToGroup(string group_openid, QQMessageRequest message, string? token = null) =>
        ReplyToGroupAsync(group_openid, message, token).GetAwaiter().GetResult();

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">子频道发送协议</see>发送一次消息；由请求中的 msg_id 或 event_id 区分被动和主动发送。</summary>
    /// <param name="channel_id">当前子频道会话的目标标识，不从其他连接推断。</param>
    /// <param name="message">按此端点允许的字段构造的发送请求。</param>
    /// <param name="file_image">可选内存图片；提供时使用 multipart，不读取磁盘或访问图片地址。</param>
    /// <param name="token">可选原始访问令牌，省略时本次独立交换。</param>
    /// <returns>返回已发送或明确待审核的结果，待审核没有新消息 ID；不自动重试，无需调用者释放传输。</returns>
    /// <exception cref="ArgumentException">目标标识、请求内容或回复上下文不合法；不会发起 HTTP 请求。</exception>
    /// <exception cref="BotAuthenticationException">无法获取本次凭证。</exception>
    /// <exception cref="BotApiException">HTTP 或平台拒绝、回执形状不正确。</exception>
    public async Task<MessageSendResponse> ReplyToChannelAsync(string channel_id, ChannelMessageRequest message, byte[]? file_image = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages";
        ValidateChannelMessage(message, file_image, directMessage: false);
        using var multipart = file_image is null ? null : CreateImageForm(message, file_image);
        return await SendOperationAsync<MessageSendResponse>(HttpMethod.Post, path, (object?)multipart ?? message, token, "发送子频道消息").ConfigureAwait(false);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">子频道消息</see>的处理结果。</summary>
    /// <inheritdoc cref="ReplyToChannelAsync(string, ChannelMessageRequest, byte[], string)"/>
    public MessageSendResponse ReplyToChannel(string channel_id, ChannelMessageRequest message, byte[]? file_image = null, string? token = null) =>
        ReplyToChannelAsync(channel_id, message, file_image, token).GetAwaiter().GetResult();

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信发送协议</see>发送一次消息；由请求中的 msg_id 或 event_id 区分被动和主动发送。</summary>
    /// <param name="guild_id">当前频道私信会话的目标标识，不从其他连接推断。</param>
    /// <param name="message">按此端点允许的字段构造的发送请求。</param>
    /// <param name="token">可选原始访问令牌，省略时本次独立交换。</param>
    /// <returns>返回已发送或明确待审核的结果，待审核没有新消息 ID；不自动重试，无需调用者释放传输。</returns>
    /// <exception cref="ArgumentException">目标标识、请求内容或回复上下文不合法；不会发起 HTTP 请求。</exception>
    /// <exception cref="BotAuthenticationException">无法获取本次凭证。</exception>
    /// <exception cref="BotApiException">HTTP 或平台拒绝、回执形状不正确。</exception>
    public async Task<MessageSendResponse> ReplyToDirectMessageAsync(string guild_id, ChannelMessageRequest message, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/dms/{PathSegment(guild_id, nameof(guild_id))}/messages";
        ValidateChannelMessage(message, null, directMessage: true);
        return await SendOperationAsync<MessageSendResponse>(HttpMethod.Post, path, message, token, "发送频道私信消息").ConfigureAwait(false);
    }

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信消息</see>的处理结果。</summary>
    /// <inheritdoc cref="ReplyToDirectMessageAsync(string, ChannelMessageRequest, string)"/>
    public MessageSendResponse ReplyToDirectMessage(string guild_id, ChannelMessageRequest message, string? token = null) =>
        ReplyToDirectMessageAsync(guild_id, message, token).GetAwaiter().GetResult();

    /// <summary>验证主动、消息回复和事件回复之间的边界，避免空标识被平台当成主动发送。</summary>
    /// <param name="msg_id">来信的消息 ID。</param>
    /// <param name="event_id">入站事件的信封 ID。</param>
    private static void ValidateReplyContext(string? msg_id, string? event_id)
    {
        if (msg_id != null && string.IsNullOrWhiteSpace(msg_id) || event_id != null && string.IsNullOrWhiteSpace(event_id) ||
            msg_id != null && event_id != null)
            throw new ArgumentException("msg_id 和 event_id 可省略，但不能同时填写或传入空白。");
    }

    /// <summary>校验 QQ 私聊或群聊选择的内容类型，以及仅私聊可用的能力。</summary>
    /// <param name="message">只发送不解析的请求。</param>
    /// <param name="singleChat">是否为用户单聊。</param>
    private static void ValidateQQMessage(QQMessageRequest message, bool singleChat)
    {
        if (message == null) throw new ArgumentNullException(nameof(message));
        ValidateReplyContext(message.msg_id, message.event_id);
        if (message.msg_seq is < 1) throw new ArgumentOutOfRangeException(nameof(message.msg_seq));
        if ((!singleChat && (message.is_wakeup.HasValue || message.input_notify != null)) ||
            (message.is_wakeup == true && (message.msg_id != null || message.event_id != null)))
            throw new ArgumentException("互动召回只用于单聊主动消息，输入状态也仅限单聊。");
        if (message.message_reference is ChannelMessageReference || (message.message_reference != null && string.IsNullOrWhiteSpace(message.message_reference.message_id)))
            throw new ArgumentException("缺少被引用消息的标识。");
        message.keyboard?.Validate(singleChat ? OutboundKeyboard.Destination.User : OutboundKeyboard.Destination.Group);

        bool valid = message.msg_type switch
        {
            0 => !string.IsNullOrWhiteSpace(message.content),
            2 => ValidMarkdown(message.markdown),
            6 => singleChat && message.input_notify is { input_type: 1, input_second: null or (>= 1 and <= 60) },
            7 => !string.IsNullOrWhiteSpace(message.media?.file_info),
            8 => message.card is { type: "tuwen", content: { } card } &&
                !string.IsNullOrWhiteSpace(card.title) && card.title!.Length <= 50 &&
                !string.IsNullOrWhiteSpace(card.description) && card.description!.Length <= 200 &&
                ValidCardUrl(card.url) && ValidCardUrl(card.pic_url),
            _ => false
        };
        if (!valid || message.msg_type != 0 && !string.IsNullOrEmpty(message.content) ||
            message.msg_type != 2 && message.markdown != null || message.msg_type != 6 && message.input_notify != null ||
            message.msg_type != 7 && message.media != null || message.msg_type != 8 && message.card != null)
            throw new ArgumentException("消息内容与所选 msg_type 不一致。");
    }

    /// <summary>图文卡片链接须为 HTTPS 且不超过平台规定长度。</summary>
    /// <param name="url">调用者给出的链接，不会被 SDK 打开。</param>
    /// <returns>是否适用于图文卡片。</returns>
    private static bool ValidCardUrl(string? url) => url is { Length: <= 1024 } &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    /// <summary>检查 Markdown 正文或选取的唯一模板。</summary>
    /// <param name="value">Markdown 请求。</param>
    /// <returns>存在一种有效正文或模板时为真。</returns>
    private static bool ValidMarkdown(OutboundMarkdown? value) => value != null &&
        (string.IsNullOrWhiteSpace(value.content) || value.@params == null) &&
        (string.IsNullOrWhiteSpace(value.content) ? 0 : 1) + (value.template_id.HasValue ? 1 : 0) +
        (string.IsNullOrWhiteSpace(value.custom_template_id) ? 0 : 1) == 1;

    /// <summary>频道与私信内容至少有一种；引用或回复 ID 自身不是消息内容。</summary>
    /// <param name="message">频道消息。</param>
    /// <param name="file_image">仅子频道 multipart 使用。</param>
    /// <param name="directMessage">是否使用仅声明 JSON 的私信端点。</param>
    private static void ValidateChannelMessage(ChannelMessageRequest message, byte[]? file_image, bool directMessage)
    {
        if (message == null) throw new ArgumentNullException(nameof(message));
        ValidateReplyContext(message.msg_id, message.event_id);
        if (message.keyboard != null)
        {
            if (directMessage || message.markdown == null || file_image != null)
                throw new ArgumentException("频道按钮只适用于文字子频道的 Markdown JSON 消息。");
            message.keyboard.Validate(OutboundKeyboard.Destination.Channel);
        }
        if (file_image is { Length: 0 } || file_image != null && message.image != null ||
            message.message_reference != null && string.IsNullOrWhiteSpace(message.message_reference.message_id) ||
            message.markdown != null && (!ValidMarkdown(message.markdown) || message.markdown.force_verify_image_resource.HasValue) ||
            string.IsNullOrWhiteSpace(message.content) && message.embed is not { Count: > 0 } && message.ark is not { Count: > 0 } &&
            string.IsNullOrWhiteSpace(message.image) && message.markdown == null && file_image == null)
            throw new ArgumentException("缺少有效的消息内容，或图片、引用参数不合法。");
    }

    /// <summary>构建<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">子频道图片 multipart</see>；嵌套 JSON 字段整体序列化为文本表单项。</summary>
    /// <param name="message">通用字段；字符串不附加 JSON 引号。</param>
    /// <param name="file_image">本次直接上传的图片字节。</param>
    /// <returns>交给本次 HTTP 请求拥有并释放的表单。</returns>
    private static MultipartFormDataContent CreateImageForm(ChannelMessageRequest message, byte[] file_image)
    {
        var fields = JsonSerializer.SerializeToNode(message, OperationJson)!.AsObject();
        var form = new MultipartFormDataContent();
        foreach (var item in fields)
        {
            if (item.Value is null) continue;
            var value = item.Value is JsonValue scalar && scalar.TryGetValue<string>(out var text)
                ? text : item.Value.ToJsonString();
            form.Add(new StringContent(value, Encoding.UTF8), item.Key);
        }
        var image = new ByteArrayContent(file_image);
        image.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(image, "file_image", "image");
        return form;
    }
}
