using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>出站消息的一项内容或整条消息的附加信息。可以直接放在 List 中；它不是线上发送的 JSON DTO。</summary>
public abstract class MessageSegment
{
    /// <summary>仅内置、具有确定协议映射的段类型可用于发送。</summary>
    private MessageSegment() { }

    /// <summary>添加字面文字；按目标消息格式保护其字面含义。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">官方协议</see>。</summary>
    /// <param name="value">字面文字，不作为 Markdown 或内嵌标签解析。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Text(string value) => new TextPart(value);

    /// <summary>追加原生 Markdown 片段，保持片段里的官方标记。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/markdown.html">官方协议</see>。</summary>
    /// <param name="value">调用者信任的原生 Markdown 片段。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment RawMarkdown(string value) => new MarkdownPart(value);

    /// <summary>使用一个完整的 Markdown 请求模型；不能再拼入其他正文。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/markdown.html">官方协议</see>。</summary>
    /// <param name="value">完整的原生 Markdown 或模板与参数。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment MarkdownBody(OutboundMarkdown value) => new MarkdownBodyPart(value);

    /// <summary>在 Markdown 中按当前位置插入图片，不访问该地址，也不是富媒体 file_info。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/markdown.html">官方协议</see>。</summary>
    /// <param name="source">公网 HTTP(S) 图片 URL 或本机器人的 qqbot-media 素材引用。</param>
    /// <param name="alt">图片替代文本，不作为原生 Markdown。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment InlineImage(string source, string alt = "") => new InlineImagePart(source, alt);

    /// <summary>发送上传完成的 QQ 富媒体；不自动上传或跨场景转换。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/rich-media.html">官方协议</see>。</summary>
    /// <param name="kind">图片、视频、语音、文件之一。</param>
    /// <param name="fileInfo">从对应单聊或群上传后取得的 file_info，不是图片 URL。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Media(MessageMediaKind kind, string fileInfo) => new MediaPart(kind, fileInfo);

    /// <summary>指定频道消息的顶层图片，不是行内图片位置。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">官方协议</see>。</summary>
    /// <param name="url">平台转存的图片 URL。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment ImageUrl(string url) => new ImageUrlPart(url);

    /// <summary>以 multipart 发送子频道图片；频道私信只声明 JSON。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">官方协议</see>。</summary>
    /// <param name="bytes">内存里的图片内容，不读取文件路径。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment ImageFile(byte[] bytes) => new ImageFilePart(bytes);

    /// <summary>为整条 Markdown 消息设置键盘，不是插入正文中的按钮。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/msg-btn.html">官方协议</see>。</summary>
    /// <param name="value">按钮模板或自定义按钮行。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Keyboard(OutboundKeyboard value) => new KeyboardPart(value);

    /// <summary>设置展示引用；与被动回复的 msg_id 是不同字段。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">官方协议</see>。</summary>
    /// <param name="id">被引用消息的标识或平台规定的引用索引。</param>
    /// <param name="ignoreError">频道专属：取引用消息失败时是否忽略。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Reference(string id, bool? ignoreError = null) => new ReferencePart(id, ignoreError);

    /// <summary>设置 QQ 图文卡片，不将它当作频道 Ark。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">官方协议</see>。</summary>
    /// <param name="value">QQ 单聊或群的图文卡片（tuwen）。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Card(OutboundCard value) => new CardPart(value);

    /// <summary>设置频道 Embed 消息对象。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">官方协议</see>。</summary>
    /// <param name="value">腾讯频道 Embed 的具名 JSON 字段。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Embed(JsonObject value) => new EmbedPart(value);

    /// <summary>设置频道 Ark 消息；不把入站 QQ 卡片当成发送模板。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">官方协议</see>。</summary>
    /// <param name="value">频道 Ark 模板 ID 和 kv 等协议字段。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Ark(JsonObject value) => new ArkPart(value);

    /// <summary>单聊输入状态提示，不构造普通聊天正文。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">官方协议</see>。</summary>
    /// <param name="seconds">可选持续秒数，1–60。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment InputStatus(int? seconds = null) => new InputPart(seconds);

    /// <summary>在支持的场景和格式下插入真正的成员提及。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html">官方协议</see>。</summary>
    /// <param name="id">该场景的成员或用户标识，不能混用普通 QQ 号与 OpenID。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Mention(string id) => new MentionPart(id);

    /// <summary>提及全体成员，实际资格与频率由平台判断。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html">官方协议</see>。</summary>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Everyone() => new EveryonePart();

    /// <summary>在频道普通文本中插入子频道链接。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/format.html">官方协议</see>。</summary>
    /// <param name="id">当前频道下的子频道标识。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment ChannelLink(string id) => new ChannelPart(id);

    /// <summary>插入频道普通正文的系统表情，不等于对消息添加表态。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/format.html">官方协议</see>。</summary>
    /// <param name="id">系统表情 ID；Unicode 表情直接作为普通文字。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment Emoji(string id) => new EmojiPart(id);

    /// <summary>在原生 Markdown 中插入输入框指令。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html">官方协议</see>。</summary>
    /// <param name="text">执行指令文本。</param>
    /// <param name="show">可选的展示文案。</param>
    /// <param name="reference">可选的引用触发设置，按指令类型的官方支持范围校验。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment InputCommand(string text, string? show = null, bool? reference = null) => new InputCommandPart(text, show, reference);

    /// <summary>在允许的场景中插入立即发送指令。参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html">官方协议</see>。</summary>
    /// <param name="text">点击后发送的指令文本。</param>
    /// <returns>可加入本次调用的有序消息段。</returns>
    public static MessageSegment EnterCommand(string text) => new EnterCommandPart(text);

    /// <summary>添加字面文字；按目标消息格式保护其字面含义。</summary>
    /// <param name="value">字面文字，不作为 Markdown 或内嵌标签解析。</param>
    internal sealed class TextPart(string value) : MessageSegment
    {
        /// <summary>字面文字，不作为 Markdown 或内嵌标签解析。</summary>
        internal string Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>追加原生 Markdown 片段，保持片段里的官方标记。</summary>
    /// <param name="value">调用者信任的原生 Markdown 片段。</param>
    internal sealed class MarkdownPart(string value) : MessageSegment
    {
        /// <summary>调用者信任的原生 Markdown 片段。</summary>
        internal string Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>使用一个完整的 Markdown 请求模型；不能再拼入其他正文。</summary>
    /// <param name="value">完整的原生 Markdown 或模板与参数。</param>
    internal sealed class MarkdownBodyPart(OutboundMarkdown value) : MessageSegment
    {
        /// <summary>完整的原生 Markdown 或模板与参数。</summary>
        internal OutboundMarkdown Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>在 Markdown 中按当前位置插入图片，不访问该地址，也不是富媒体 file_info。</summary>
    /// <param name="source">公网 HTTP(S) 图片 URL 或本机器人的 qqbot-media 素材引用。</param>
    /// <param name="alt">图片替代文本，不作为原生 Markdown。</param>
    internal sealed class InlineImagePart(string source, string alt) : MessageSegment
    {
        /// <summary>公网 HTTP(S) 图片 URL 或本机器人的 qqbot-media 素材引用。</summary>
        internal string Source { get; } = source ?? throw new ArgumentNullException(nameof(source));
        /// <summary>图片替代文本，不作为原生 Markdown。</summary>
        internal string Alt { get; } = alt ?? throw new ArgumentNullException(nameof(alt));
    }

    /// <summary>发送上传完成的 QQ 富媒体；不自动上传或跨场景转换。</summary>
    /// <param name="kind">图片、视频、语音、文件之一。</param>
    /// <param name="fileInfo">从对应单聊或群上传后取得的 file_info，不是图片 URL。</param>
    internal sealed class MediaPart(MessageMediaKind kind, string fileInfo) : MessageSegment
    {
        /// <summary>图片、视频、语音、文件之一。</summary>
        internal MessageMediaKind Kind { get; } = kind;
        /// <summary>从对应单聊或群上传后取得的 file_info，不是图片 URL。</summary>
        internal string FileInfo { get; } = fileInfo ?? throw new ArgumentNullException(nameof(fileInfo));
    }

    /// <summary>指定频道消息的顶层图片，不是行内图片位置。</summary>
    /// <param name="url">平台转存的图片 URL。</param>
    internal sealed class ImageUrlPart(string url) : MessageSegment
    {
        /// <summary>平台转存的图片 URL。</summary>
        internal string Url { get; } = url ?? throw new ArgumentNullException(nameof(url));
    }

    /// <summary>以 multipart 发送子频道图片；频道私信只声明 JSON。</summary>
    /// <param name="bytes">内存里的图片内容，不读取文件路径。</param>
    internal sealed class ImageFilePart(byte[] bytes) : MessageSegment
    {
        /// <summary>内存里的图片内容，不读取文件路径。</summary>
        internal byte[] Bytes { get; } = (byte[])(bytes ?? throw new ArgumentNullException(nameof(bytes))).Clone();
    }

    /// <summary>为整条 Markdown 消息设置键盘，不是插入正文中的按钮。</summary>
    /// <param name="value">按钮模板或自定义按钮行。</param>
    internal sealed class KeyboardPart(OutboundKeyboard value) : MessageSegment
    {
        /// <summary>按钮模板或自定义按钮行。</summary>
        internal OutboundKeyboard Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>设置展示引用；与被动回复的 msg_id 是不同字段。</summary>
    /// <param name="id">被引用消息的标识或平台规定的引用索引。</param>
    /// <param name="ignoreError">频道专属：取引用消息失败时是否忽略。</param>
    internal sealed class ReferencePart(string id, bool? ignoreError) : MessageSegment
    {
        /// <summary>被引用消息的标识或平台规定的引用索引。</summary>
        internal string Id { get; } = id ?? throw new ArgumentNullException(nameof(id));
        /// <summary>频道专属：取引用消息失败时是否忽略。</summary>
        internal bool? IgnoreError { get; } = ignoreError;
    }

    /// <summary>设置 QQ 图文卡片，不将它当作频道 Ark。</summary>
    /// <param name="value">QQ 单聊或群的图文卡片（tuwen）。</param>
    internal sealed class CardPart(OutboundCard value) : MessageSegment
    {
        /// <summary>QQ 单聊或群的图文卡片（tuwen）。</summary>
        internal OutboundCard Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>设置频道 Embed 消息对象。</summary>
    /// <param name="value">腾讯频道 Embed 的具名 JSON 字段。</param>
    internal sealed class EmbedPart(JsonObject value) : MessageSegment
    {
        /// <summary>腾讯频道 Embed 的具名 JSON 字段。</summary>
        internal JsonObject Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>设置频道 Ark 消息；不把入站 QQ 卡片当成发送模板。</summary>
    /// <param name="value">频道 Ark 模板 ID 和 kv 等协议字段。</param>
    internal sealed class ArkPart(JsonObject value) : MessageSegment
    {
        /// <summary>频道 Ark 模板 ID 和 kv 等协议字段。</summary>
        internal JsonObject Value { get; } = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>单聊输入状态提示，不构造普通聊天正文。</summary>
    /// <param name="seconds">可选持续秒数，1–60。</param>
    internal sealed class InputPart(int? seconds) : MessageSegment
    {
        /// <summary>可选持续秒数，1–60。</summary>
        internal int? Seconds { get; } = seconds;
    }

    /// <summary>在支持的场景和格式下插入真正的成员提及。</summary>
    /// <param name="id">该场景的成员或用户标识，不能混用普通 QQ 号与 OpenID。</param>
    internal sealed class MentionPart(string id) : MessageSegment
    {
        /// <summary>该场景的成员或用户标识，不能混用普通 QQ 号与 OpenID。</summary>
        internal string Id { get; } = id ?? throw new ArgumentNullException(nameof(id));
    }

    /// <summary>提及全体成员，实际资格与频率由平台判断。</summary>
    internal sealed class EveryonePart() : MessageSegment
    {
    }

    /// <summary>在频道普通文本中插入子频道链接。</summary>
    /// <param name="id">当前频道下的子频道标识。</param>
    internal sealed class ChannelPart(string id) : MessageSegment
    {
        /// <summary>当前频道下的子频道标识。</summary>
        internal string Id { get; } = id ?? throw new ArgumentNullException(nameof(id));
    }

    /// <summary>插入频道普通正文的系统表情，不等于对消息添加表态。</summary>
    /// <param name="id">系统表情 ID；Unicode 表情直接作为普通文字。</param>
    internal sealed class EmojiPart(string id) : MessageSegment
    {
        /// <summary>系统表情 ID；Unicode 表情直接作为普通文字。</summary>
        internal string Id { get; } = id ?? throw new ArgumentNullException(nameof(id));
    }

    /// <summary>在原生 Markdown 中插入输入框指令。</summary>
    /// <param name="text">执行指令文本。</param>
    /// <param name="show">可选的展示文案。</param>
    /// <param name="reference">可选的引用触发设置，按指令类型的官方支持范围校验。</param>
    internal sealed class InputCommandPart(string text, string? show, bool? reference) : MessageSegment
    {
        /// <summary>执行指令文本。</summary>
        internal new string Text { get; } = text ?? throw new ArgumentNullException(nameof(text));
        /// <summary>可选的展示文案。</summary>
        internal string? Show { get; } = show;
        /// <summary>可选的引用触发设置，按指令类型的官方支持范围校验。</summary>
        internal new bool? Reference { get; } = reference;
    }

    /// <summary>在允许的场景中插入立即发送指令。</summary>
    /// <param name="text">点击后发送的指令文本。</param>
    internal sealed class EnterCommandPart(string text) : MessageSegment
    {
        /// <summary>点击后发送的指令文本。</summary>
        internal new string Text { get; } = text ?? throw new ArgumentNullException(nameof(text));
    }
}
