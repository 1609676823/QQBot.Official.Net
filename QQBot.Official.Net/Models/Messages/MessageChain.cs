using System.Collections;
using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>按插入顺序保存要发成一条消息的内容。可用集合初始化器或链式调用；发送时才校验目标场景。</summary>
/// <remarks>仅用于构造本次发送，不保证线程安全；不自动拆包、上传或重试。</remarks>
public sealed class MessageChain : IReadOnlyList<MessageSegment>
{
    private readonly List<MessageSegment> segments = new();

    /// <summary>创建空链，默认由内容段决定协议表示。</summary>
    /// <param name="format">本链的显式格式，作为发送时的默认选择。</param>
    public MessageChain(MessageFormat format = MessageFormat.Auto)
    {
        if (format is not (MessageFormat.Auto or MessageFormat.Text or MessageFormat.Markdown))
            throw new ArgumentOutOfRangeException(nameof(format));
        Format = format;
    }

    /// <summary>此消息链选择的表示方式。</summary>
    public MessageFormat Format { get; }

    /// <summary>以 Markdown 顺序拼接文字和行内图片。</summary>
    /// <returns>一条新的 Markdown 消息链。</returns>
    public static MessageChain Markdown() => new(MessageFormat.Markdown);

    /// <summary>当前段数，不等于要发送的消息条数。</summary>
    public int Count => segments.Count;

    /// <summary>读取指定位置的段。</summary>
    /// <param name="index">从零开始的位置。</param>
    public MessageSegment this[int index] => segments[index];

    /// <summary>追加一个段；也供集合初始化器使用。</summary>
    /// <param name="segment">非空消息段。</param>
    /// <returns>当前链，以便继续追加。</returns>
    public MessageChain Add(MessageSegment segment)
    {
        segments.Add(segment ?? throw new ArgumentNullException(nameof(segment)));
        return this;
    }

    /// <inheritdoc/>
    public IEnumerator<MessageSegment> GetEnumerator() => segments.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc cref="MessageSegment.Text"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Text(string value) => Add(MessageSegment.Text(value));

    /// <inheritdoc cref="MessageSegment.RawMarkdown"/>
    /// <returns>当前消息链。</returns>
    public MessageChain RawMarkdown(string value) => Add(MessageSegment.RawMarkdown(value));

    /// <inheritdoc cref="MessageSegment.MarkdownBody"/>
    /// <returns>当前消息链。</returns>
    public MessageChain MarkdownBody(OutboundMarkdown value) => Add(MessageSegment.MarkdownBody(value));

    /// <inheritdoc cref="MessageSegment.InlineImage"/>
    /// <returns>当前消息链。</returns>
    public MessageChain InlineImage(string source, string alt = "") => Add(MessageSegment.InlineImage(source, alt));

    /// <inheritdoc cref="MessageSegment.Media"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Media(MessageMediaKind kind, string fileInfo) => Add(MessageSegment.Media(kind, fileInfo));

    /// <inheritdoc cref="MessageSegment.ImageUrl"/>
    /// <returns>当前消息链。</returns>
    public MessageChain ImageUrl(string url) => Add(MessageSegment.ImageUrl(url));

    /// <inheritdoc cref="MessageSegment.ImageFile"/>
    /// <returns>当前消息链。</returns>
    public MessageChain ImageFile(byte[] bytes) => Add(MessageSegment.ImageFile(bytes));

    /// <inheritdoc cref="MessageSegment.Keyboard"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Keyboard(OutboundKeyboard value) => Add(MessageSegment.Keyboard(value));

    /// <inheritdoc cref="MessageSegment.Reference"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Reference(string id, bool? ignoreError = null) => Add(MessageSegment.Reference(id, ignoreError));

    /// <inheritdoc cref="MessageSegment.Card"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Card(OutboundCard value) => Add(MessageSegment.Card(value));

    /// <inheritdoc cref="MessageSegment.Embed"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Embed(JsonObject value) => Add(MessageSegment.Embed(value));

    /// <inheritdoc cref="MessageSegment.Ark"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Ark(JsonObject value) => Add(MessageSegment.Ark(value));

    /// <inheritdoc cref="MessageSegment.InputStatus"/>
    /// <returns>当前消息链。</returns>
    public MessageChain InputStatus(int? seconds = null) => Add(MessageSegment.InputStatus(seconds));

    /// <inheritdoc cref="MessageSegment.Mention"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Mention(string id) => Add(MessageSegment.Mention(id));

    /// <inheritdoc cref="MessageSegment.Everyone"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Everyone() => Add(MessageSegment.Everyone());

    /// <inheritdoc cref="MessageSegment.ChannelLink"/>
    /// <returns>当前消息链。</returns>
    public MessageChain ChannelLink(string id) => Add(MessageSegment.ChannelLink(id));

    /// <inheritdoc cref="MessageSegment.Emoji"/>
    /// <returns>当前消息链。</returns>
    public MessageChain Emoji(string id) => Add(MessageSegment.Emoji(id));

    /// <inheritdoc cref="MessageSegment.InputCommand"/>
    /// <returns>当前消息链。</returns>
    public MessageChain InputCommand(string text, string? show = null, bool? reference = null) => Add(MessageSegment.InputCommand(text, show, reference));

    /// <inheritdoc cref="MessageSegment.EnterCommand"/>
    /// <returns>当前消息链。</returns>
    public MessageChain EnterCommand(string text) => Add(MessageSegment.EnterCommand(text));
}
