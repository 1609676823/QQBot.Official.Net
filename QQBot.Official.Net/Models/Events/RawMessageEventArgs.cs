namespace QQBot.Official.Net.Models.Events;

/// <summary>网关发来的一条完整文本报文。Text 保留原文，不反序列化或重排 JSON。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
public sealed class RawMessageEventArgs : EventArgs
{
    /// <summary>封装已重组的网关下行文本，不修改原文。</summary>
    /// <param name="text">本次完整的 UTF-8 解码文本。</param>
    internal RawMessageEventArgs(string text) => Text = text;
    /// <summary>完整 UTF-8 文本的解码结果，保留空白和原始字段顺序。</summary>
    public string Text { get; }

    /// <summary>按需识别<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">QQ 消息</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html">频道消息</see>的完整内容，包括只有附件的来信。不触发强类型事件，不下载附件。</summary>
    /// <returns>识别出的消息内容；非消息或无效信封返回 null。</returns>
    public ReceivedMessageChain? ParseMessageChain() => ReceivedMessageChain.Parse(Text);

    /// <summary>按需识别<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html">频道表情表态添加或移除</see>；它是对已有目标的操作，不是新消息。</summary>
    /// <returns>识别出的表态，或在其他事件和无效信封时返回 null。</returns>
    public ReceivedMessageReaction? ParseReaction() => ReceivedMessageReaction.Parse(Text);
}
