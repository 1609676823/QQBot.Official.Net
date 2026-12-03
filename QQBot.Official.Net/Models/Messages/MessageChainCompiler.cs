using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>把一条有顺序的业务消息转换为指定场景的一次发送请求；不联网、不上传、不拆分或回退为其他格式。</summary>
internal static class MessageChainCompiler
{
    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">单聊</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">群消息</see>的单一 msg_type 选择正文。</summary>
    /// <param name="segments">按用户编排顺序提供的消息段。</param>
    /// <param name="format">显式指定正文格式，或按有明确协议含义的段选择。</param>
    /// <param name="singleChat">true 为 QQ 单聊，false 为 QQ 群。</param>
    /// <param name="deferKeyboardValidation">仅供随后必经原生 DTO 校验的发送入口使用，避免对自定义布局重复遍历。</param>
    /// <returns>不含本次主动/被动发送上下文的请求。</returns>
    internal static QQMessageRequest ToQQ(IReadOnlyList<MessageSegment> segments, MessageFormat format, bool singleChat, bool deferKeyboardValidation = false)
    {
        var body = ReadBody(segments, format, out var keyboard, out var reference);
        var request = new QQMessageRequest();
        switch (body[0])
        {
            case MessageSegment.MediaPart media:
                RequireStandalone(body, format);
                if (media.Kind is not (MessageMediaKind.Image or MessageMediaKind.Video or MessageMediaKind.Voice or MessageMediaKind.File) ||
                    string.IsNullOrWhiteSpace(media.FileInfo))
                    throw new ArgumentException("富媒体需要有效的种类及属于当前会话的 file_info。");
                request.msg_type = 7;
                request.media = new OutboundMedia { file_info = media.FileInfo };
                break;
            case MessageSegment.CardPart card:
                RequireStandalone(body, format);
                var fields = card.Value?.content;
                if (card.Value?.type != "tuwen" || string.IsNullOrWhiteSpace(fields?.title) || fields!.title!.Length > 50 ||
                    string.IsNullOrWhiteSpace(fields.description) || fields.description!.Length > 200 ||
                    !ValidCardLink(fields.url) || !ValidCardLink(fields.pic_url))
                    throw new ArgumentException("图文卡片需要有效的标题、说明及两个 HTTPS 地址。");
                request.msg_type = 8;
                request.card = card.Value;
                break;
            case MessageSegment.InputPart input:
                RequireStandalone(body, format);
                if (!singleChat || keyboard != null || reference != null) throw new NotSupportedException("输入状态只用于单聊，不能附带其他内容。");
                if (input.Seconds is < 1 or > 60) throw new ArgumentOutOfRangeException(nameof(segments), "输入状态持续时间应在 1–60 秒之间。");
                request.msg_type = 6;
                request.input_notify = new OutboundInputNotify { input_type = 1, input_second = input.Seconds };
                break;
            default:
                var text = CompileInline(body, format, singleChat ? Scene.User : Scene.Group);
                request.content = text.Plain;
                request.markdown = text.Markdown;
                request.msg_type = text.Markdown is null ? 0 : 2;
                break;
        }

        if (keyboard != null)
        {
            if (request.msg_type != 2) throw new NotSupportedException("链式键盘需要一条 Markdown 正文，不会把其他消息自动改为 Markdown。");
            if (!deferKeyboardValidation) keyboard.Value.Validate(singleChat ? OutboundKeyboard.Destination.User : OutboundKeyboard.Destination.Group);
            request.keyboard = keyboard.Value;
        }
        if (reference != null)
        {
            if (reference.IgnoreError.HasValue) throw new NotSupportedException("ignore_get_message_error 只适用于频道引用。");
            request.message_reference = new OutboundReference { message_id = reference.Id };
        }
        return request;
    }

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">子频道</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信">频道私信</see>编译。只有子频道可另外给出图像文件。</summary>
    /// <param name="segments">有序消息内容和修饰字段。</param>
    /// <param name="format">显式或自动的正文格式。</param>
    /// <param name="directMessage">是否向频道私信会话发送。</param>
    /// <param name="fileImage">待作为 multipart 文件发送的图像字节；本方法不上传。</param>
    /// <param name="deferKeyboardValidation">仅供随后必经原生 DTO 校验的发送入口使用。</param>
    /// <returns>只描述本次消息内容的频道请求。</returns>
    internal static ChannelMessageRequest ToChannel(IReadOnlyList<MessageSegment> segments, MessageFormat format, bool directMessage, out byte[]? fileImage, bool deferKeyboardValidation = false)
    {
        fileImage = null;
        var body = ReadBody(segments, format, out var keyboard, out var reference);
        if (keyboard != null && directMessage) throw new NotSupportedException("频道私信没有独立的键盘发送依据。");
        var request = new ChannelMessageRequest();
        if (reference != null) request.message_reference = new ChannelMessageReference { message_id = reference.Id, ignore_get_message_error = reference.IgnoreError };

        // image/file_image 是单独字段而非文内位置；仅支持一张独立图或整段说明加末尾的一张图。
        if (body[body.Count - 1] is MessageSegment.ImageUrlPart url)
        {
            if (!Uri.TryCreate(url.Url, UriKind.Absolute, out var target) || target.Scheme is not ("http" or "https") || string.IsNullOrEmpty(target.Host))
                throw new ArgumentException("频道图片需要 HTTP 或 HTTPS 的绝对地址。");
            request.image = url.Url;
            body.RemoveAt(body.Count - 1);
        }
        else if (body[body.Count - 1] is MessageSegment.ImageFilePart image)
        {
            if (directMessage) throw new NotSupportedException("频道私信只定义了 JSON 发送，不支持 file_image。");
            if (image.Bytes is not { Length: > 0 }) throw new ArgumentException("图片文件不能为空。");
            fileImage = image.Bytes;
            body.RemoveAt(body.Count - 1);
        }
        bool hasImage = request.image != null || fileImage != null;
        if (hasImage && keyboard != null) throw new NotSupportedException("原生图片不能和 Markdown 键盘拼装。");
        if (hasImage && (format == MessageFormat.Markdown || body.Any(s => s is not (MessageSegment.TextPart or MessageSegment.MentionPart or MessageSegment.EveryonePart or MessageSegment.ChannelPart or MessageSegment.EmojiPart))))
            throw new NotSupportedException("原生图片只支持单图或普通文字说明加末图；有序图文应显式使用 Markdown 内联图片。");
        if (body.Count == 0) return request;

        switch (body[0])
        {
            case MessageSegment.ArkPart ark:
                RequireStandalone(body, format);
                ValidateArk(ark.Value);
                request.ark = ark.Value;
                break;
            case MessageSegment.EmbedPart embed:
                RequireStandalone(body, format);
                ValidateEmbed(embed.Value);
                request.embed = embed.Value;
                break;
            default:
                var text = CompileInline(body, format, directMessage ? Scene.Direct : Scene.Channel);
                request.content = text.Plain;
                request.markdown = text.Markdown;
                break;
        }
        if (keyboard != null)
        {
            if (request.markdown == null) throw new NotSupportedException("文字子频道键盘只能挂在 Markdown 消息底部。");
            if (!deferKeyboardValidation) keyboard.Value.Validate(OutboundKeyboard.Destination.Channel);
            request.keyboard = keyboard.Value;
        }
        return request;
    }

    /// <summary>保留内容段的原顺序；引用和键盘是附属字段而不是占位符，同类字段不能重复。</summary>
    /// <param name="segments">本次发送的所有段。</param><param name="format">只接受声明过的模式。</param>
    /// <param name="keyboard">可选键盘。</param><param name="reference">可选引用。</param>
    /// <returns>至少包含一个内容段的独立列表。</returns>
    private static List<MessageSegment> ReadBody(IReadOnlyList<MessageSegment> segments, MessageFormat format,
        out MessageSegment.KeyboardPart? keyboard, out MessageSegment.ReferencePart? reference)
    {
        if (segments is null) throw new ArgumentNullException(nameof(segments));
        if (format is not (MessageFormat.Auto or MessageFormat.Text or MessageFormat.Markdown)) throw new ArgumentOutOfRangeException(nameof(format));
        keyboard = null;
        reference = null;
        var body = new List<MessageSegment>();
        foreach (var part in segments)
        {
            switch (part)
            {
                case null: throw new ArgumentException("消息链含空段。", nameof(segments));
                case MessageSegment.KeyboardPart k:
                    if (keyboard != null) throw new ArgumentException("一条消息只有一个键盘。");
                    keyboard = k;
                    break;
                case MessageSegment.ReferencePart r:
                    if (reference != null || string.IsNullOrWhiteSpace(r.Id)) throw new ArgumentException("一条消息仅可引用一个非空消息 ID。");
                    reference = r;
                    break;
                default: body.Add(part); break;
            }
        }
        if (body.Count == 0) throw new ArgumentException("键盘和引用均不是正文；消息链缺少内容。", nameof(segments));
        return body;
    }

    /// <summary>区分 QQ 单聊、群、文字子频道和频道私信；内容渲染能力不能从其他场景推断。</summary>
    private enum Scene
    {
        /// <summary>QQ 用户单聊。</summary>
        User,
        /// <summary>QQ 群。</summary>
        Group,
        /// <summary>文字子频道。</summary>
        Channel,
        /// <summary>频道私信。</summary>
        Direct
    }

    /// <summary>渲染顺序与输入一致。<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html">文本交互标签</see>与原生 <see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/markdown.html">Markdown</see>只在有协议依据的场景启用。</summary>
    /// <param name="body">不含键盘、引用或末尾原生图的内容。</param><param name="format">请求格式。</param><param name="scene">发送场景。</param>
    /// <returns>普通文本或一种 Markdown 对象；两者互斥。</returns>
    private static (string? Plain, OutboundMarkdown? Markdown) CompileInline(List<MessageSegment> body, MessageFormat format, Scene scene)
    {
        bool needsMarkdown = body.Any(s => s is MessageSegment.MarkdownPart or MessageSegment.MarkdownBodyPart or MessageSegment.InlineImagePart or
            MessageSegment.InputCommandPart or MessageSegment.EnterCommandPart || (scene == Scene.Group && s is MessageSegment.MentionPart));
        if (format == MessageFormat.Text && needsMarkdown) throw new NotSupportedException("该段需要 Markdown，不能作为纯文本发送。");
        bool markdown = format == MessageFormat.Markdown || needsMarkdown;
        if (body[0] is MessageSegment.MarkdownBodyPart whole)
        {
            if (body.Count != 1) throw new NotSupportedException("完整 Markdown 对象或模板不能与其他正文拼接。");
            ValidateMarkdownBody(whole.Value, scene);
            return (null, whole.Value);
        }
        var text = new StringBuilder();
        for (int i = 0; i < body.Count; i++)
        {
            var part = body[i];
            switch (part)
            {
                case MessageSegment.TextPart literal:
                    // 相邻字面片段必须作为一段检查，不能将保留标签拆成两个 Text 而绕过。
                    if (i + 1 < body.Count && body[i + 1] is MessageSegment.TextPart)
                    {
                        var run = new StringBuilder(literal.Value);
                        while (i + 1 < body.Count && body[i + 1] is MessageSegment.TextPart next) { run.Append(next.Value); i++; }
                        AppendLiteral(text, run.ToString(), markdown, scene);
                    }
                    else AppendLiteral(text, literal.Value, markdown, scene);
                    break;
                case MessageSegment.MarkdownPart raw:
                    text.Append(raw.Value);
                    break;
                case MessageSegment.InlineImagePart img:
                    AppendMarkdownImage(text, img);
                    break;
                case MessageSegment.MentionPart mention:
                    if (scene is not (Scene.Group or Scene.Channel)) throw new NotSupportedException("成员提及仅用于群 Markdown 或文字子频道。");
                    CheckTagId(mention.Id);
                    text.Append("<qqbot-at-user id=\"").Append(mention.Id).Append("\" />");
                    break;
                case MessageSegment.EveryonePart:
                    if (scene is not (Scene.Group or Scene.Channel)) throw new NotSupportedException("此会话未声明全员提醒能力。");
                    text.Append("<qqbot-at-everyone />");
                    break;
                case MessageSegment.ChannelPart channel:
                    if (scene != Scene.Channel || markdown) throw new NotSupportedException("子频道跳转仅用于文字子频道的普通正文。");
                    CheckTagId(channel.Id);
                    text.Append("<#").Append(channel.Id).Append('>');
                    break;
                case MessageSegment.EmojiPart emoji:
                    if (scene != Scene.Channel || markdown) throw new NotSupportedException("系统表情标签仅用于文字子频道的普通正文；Unicode 表情请用文本段。");
                    if (string.IsNullOrWhiteSpace(emoji.Id) || emoji.Id.Any(c => c is < '0' or > '9')) throw new ArgumentException("系统表情需要十进制 ID。");
                    text.Append("<emoji:").Append(emoji.Id).Append('>');
                    break;
                case MessageSegment.InputCommandPart input:
                    AppendCommand(text, false, input.Text, input.Show, input.Reference);
                    break;
                case MessageSegment.EnterCommandPart enter:
                    if (scene != Scene.User) throw new NotSupportedException("回车指令仅支持 QQ 单聊 Markdown。");
                    AppendCommand(text, true, enter.Text, null, null);
                    break;
                default: throw new NotSupportedException("这些内容段无法按原顺序通过本场景的一次发送表达。");
            }
        }
        string result = text.ToString();
        if (string.IsNullOrWhiteSpace(result)) throw new ArgumentException("消息正文不能为空白。");
        return markdown ? (null, new OutboundMarkdown { content = result }) : (result, null);
    }

    /// <summary>独占内容类型不会被拼接，也不会在强制文本或 Markdown 模式下静默改型。</summary>
    /// <param name="body">原有正文。</param><param name="format">所选格式。</param>
    private static void RequireStandalone(List<MessageSegment> body, MessageFormat format)
    {
        if (body.Count != 1 || format != MessageFormat.Auto) throw new NotSupportedException("该内容必须独立发送，不支持拼接或改型。");
    }

    /// <summary>按字面追加普通文本，不将用户输入当作标签或 Markdown 语法。</summary>
    /// <param name="output">正文缓冲区。</param><param name="value">字面文本。</param><param name="markdown">是否渲染 Markdown。</param><param name="scene">目标会话。</param>
    private static void AppendLiteral(StringBuilder output, string value, bool markdown, Scene scene)
    {
        if (value is null) throw new ArgumentNullException(nameof(value));
        if (!markdown && value.IndexOf("@everyone", StringComparison.OrdinalIgnoreCase) >= 0)
            throw new ArgumentException("普通文字中含保留的全员交互标记；要实际提及请使用 Everyone 段。");
        if (!markdown && scene is Scene.User or Scene.Group)
        {
            if (value.IndexOf("<qqbot-", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("普通 QQ 文本中的保留交互标签不能冒充字面文本。");
            output.Append(value);
            return;
        }
        // 频道 content 按内嵌格式页转义 &<>；Markdown 再保护会改变字面含义的标点。
        foreach (char c in value)
        {
            switch (c)
            {
                case '&': output.Append("&amp;"); break;
                case '<': output.Append("&lt;"); break;
                case '>': output.Append("&gt;"); break;
                default:
                    if (markdown && @"\`*_[]()#~!+-|.@".IndexOf(c) >= 0) output.Append('\\');
                    output.Append(c);
                    break;
            }
        }
    }

    /// <summary>写入显式 Markdown 内联图片；既不读取本地文件，也不自动请求上传或改写已签名地址。</summary>
    /// <param name="target">当前正文。</param><param name="part">地址与替代文字。</param>
    private static void AppendMarkdownImage(StringBuilder target, MessageSegment.InlineImagePart part)
    {
        var source = part.Source;
        if (string.IsNullOrWhiteSpace(source) || source.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '(' or ')' or '<' or '>' or '\\') ||
            !Uri.TryCreate(source, UriKind.Absolute, out var url) || string.IsNullOrEmpty(url.Host) || !string.IsNullOrEmpty(url.UserInfo) ||
            !(url.Scheme is "https" or "http" || (url.Scheme == "qqbot-media" && url.Host == "image" && url.IsDefaultPort &&
                url.AbsolutePath.StartsWith("/v1/", StringComparison.Ordinal) && url.AbsolutePath.Length > 4 && url.Query.Length == 0 && url.Fragment.Length == 0)))
            throw new ArgumentException("内联图片需要可直接嵌入的 HTTP(S) URL 或 qqbot-media://image/v1/ 引用。");
        if (part.Alt is null || part.Alt.Any(char.IsControl)) throw new ArgumentException("图片替代文本不能含换行或控制符。");
        target.Append("![");
        AppendLiteral(target, part.Alt, true, Scene.User);
        target.Append("](").Append(source).Append(')');
    }

    /// <summary>将命令属性独立 URL 编码一次；只在参数指令中允许 show/reference。</summary>
    /// <param name="output">当前正文。</param><param name="enter">是否直接发送。</param><param name="command">原始命令文字。</param><param name="show">可选的展示文字。</param><param name="reference">可选的引用设置。</param>
    private static void AppendCommand(StringBuilder output, bool enter, string command, string? show, bool? reference)
    {
        if (string.IsNullOrWhiteSpace(command) || new StringInfo(command).LengthInTextElements > 100 ||
            (show != null && new StringInfo(show).LengthInTextElements > 100))
            throw new ArgumentException("命令必填，命令及展示文字最多一百个字符。");
        if (enter && (show != null || reference.HasValue)) throw new NotSupportedException("回车指令没有 show 或 reference 属性。");
        output.Append(enter ? "<qqbot-cmd-enter text=\"" : "<qqbot-cmd-input text=\"").Append(Uri.EscapeDataString(command)).Append('"');
        if (show != null) output.Append(" show=\"").Append(Uri.EscapeDataString(show)).Append('"');
        if (reference.HasValue) output.Append(" reference=\"").Append(reference.Value ? "true" : "false").Append('"');
        output.Append(" />");
    }

    /// <summary>标识是协议参数，不允许插入标签、属性或未转义的实体。</summary><param name="id">原始平台标识。</param>
    private static void CheckTagId(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '"' or '\'' or '<' or '>' or '&' or '\\'))
            throw new ArgumentException("标签中的标识无效。");
    }

    /// <summary>拒绝任意套入的模板与正文、多个不同模板或不属于该端点的参数。</summary><param name="value">完整 Markdown 对象。</param><param name="scene">目标场景。</param>
    private static void ValidateMarkdownBody(OutboundMarkdown value, Scene scene)
    {
        if (value is null || (value.content is null ? 0 : 1) + (value.template_id.HasValue ? 1 : 0) +
            (value.custom_template_id is null ? 0 : 1) != 1 || value.content != null && (string.IsNullOrWhiteSpace(value.content) || value.@params != null) ||
            value.custom_template_id != null && string.IsNullOrWhiteSpace(value.custom_template_id) ||
            value.force_verify_image_resource.HasValue && scene is Scene.Channel or Scene.Direct)
            throw new ArgumentException("请选择原生 Markdown 或一种模板；字段不能跨场景混用。");
        if (value.@params != null)
        {
            foreach (var entry in value.@params)
            {
                if (entry?["key"] is not JsonValue key || !key.TryGetValue<string>(out var k) || string.IsNullOrWhiteSpace(k) ||
                    entry["values"] is not JsonArray list || list.Count == 0 || list.Any(v => v is not JsonValue s || !s.TryGetValue<string>(out var str) ||
                        ((scene is Scene.User or Scene.Group) && str.Length == 0) || str.IndexOfAny(new[] { '\r', '\n' }) >= 0))
                    throw new ArgumentException("模板参数需要 key 和不带换行的字符串 values；单聊和群聊不支持空参数值。");
            }
        }
    }

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/ark.html">Ark 模板</see>检查模板号以及字符串或对象列表的变量，不猜测应用已获准的模板集合。</summary>
    /// <param name="ark">原样提交的模板 JSON。</param>
    private static void ValidateArk(JsonObject ark)
    {
        if (ark["template_id"] is not JsonValue id || !id.TryGetValue<int>(out var template) || template <= 0 ||
            ark["kv"] is not JsonArray { Count: > 0 } variables)
            throw new ArgumentException("Ark 需要有效的整数 template_id 和非空 kv 数组。");
        foreach (var node in variables)
        {
            if (node is not JsonObject variable || !HasText(variable["key"]))
                throw new ArgumentException("Ark 变量缺少 key。");
            if (variable["value"] is JsonValue value && value.TryGetValue<string>(out _) && variable["obj"] == null) continue;
            if (variable["value"] != null || variable["obj"] is not JsonArray objects)
                throw new ArgumentException("Ark 变量需要字符串 value 或 obj 数组。");
            foreach (var entry in objects)
            {
                if (entry is not JsonObject element || element["obj_kv"] is not JsonArray values ||
                    values.Any(v => v is not JsonObject field || !HasText(field["key"]) ||
                        field["value"] is not JsonValue item || !item.TryGetValue<string>(out _)))
                    throw new ArgumentException("Ark 的 obj 元素需要有效的 obj_kv 键值列表。");
            }
        }
    }

    /// <summary>按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/embed.html">Embed 消息</see>检查标题及文本字段，不把无关扩展键或仅弹窗提示当作有效正文。</summary>
    /// <param name="embed">原样提交的 Embed JSON。</param>
    private static void ValidateEmbed(JsonObject embed)
    {
        if (embed["title"] != null && !HasText(embed["title"]) || embed["prompt"] != null && !HasText(embed["prompt"]) ||
            embed["thumbnail"] != null && (embed["thumbnail"] is not JsonObject thumbnail || !HasText(thumbnail["url"])))
            throw new ArgumentException("Embed 标题、提示或缩略图字段无效。");
        if (embed["fields"] != null && (embed["fields"] is not JsonArray fields ||
            fields.Any(v => v is not JsonObject member || !HasText(member["name"]))))
            throw new ArgumentException("Embed 的 fields 必须是包含文本 name 的对象数组。");
        if (!HasText(embed["title"]) && embed["fields"] is not JsonArray { Count: > 0 })
            throw new ArgumentException("Embed 至少需要标题或可显示的文本字段。");
    }

    /// <summary>检查出站结构中的具名字符串，不转换数字或布尔值。</summary><param name="node">字段值。</param><returns>是否有非空白文字。</returns>
    private static bool HasText(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text);

    /// <summary>校验图文卡片允许的 HTTPS 地址与官方长度限制，不下载资源。</summary><param name="url">原始地址。</param><returns>是否可作为卡片链接。</returns>
    private static bool ValidCardLink(string? url) => url is { Length: <= 1024 } && Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);
}
