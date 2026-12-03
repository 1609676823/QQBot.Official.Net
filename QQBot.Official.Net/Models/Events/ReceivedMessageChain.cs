using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>QQ 单聊、群聊和频道来信的只读内容视图；保留各协议字段和数组内顺序，不将字段顺序伪造成可发送的消息链。</summary>
/// <remarks>对应<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html">单聊</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群全量消息</see>和<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html">频道 Message</see>。旧文本事件的发布条件不因此改变。</remarks>
public sealed class ReceivedMessageChain : ReceivedGatewayEnvelope
{
    /// <summary>创建空视图；可给 <see cref="ReceivedGatewayEnvelope.realJsonstring"/> 赋值以替换输入。</summary>
    public ReceivedMessageChain() { }

    /// <summary>当前事件类型的内容字段；不是约定的消息派发时为 null。</summary>
    [JsonPropertyName("d")] public ReceivedMessageContent? Data { get; private set; }

    /// <summary>原样的消息正文。没有正文不代表没有附件或其他内容。</summary>
    [JsonIgnore] public string? Content => Data?.Content;
    /// <summary>依照附件数组的原始顺序呈现，不推断它们与正文的交错位置。</summary>
    [JsonIgnore] public IReadOnlyList<GroupMessageAttachment>? Attachments => Data?.Attachments;
    /// <summary>群或频道的提及对象；不会剥离或重写正文中的提及标记。</summary>
    [JsonIgnore] public IReadOnlyList<ReceivedMessageUser>? Mentions => Data?.Mentions;
    /// <summary>QQ 结构化卡片，不是频道 Ark。</summary>
    [JsonIgnore] public GroupMessageArk? ArkData => Data?.ArkData;
    /// <summary>频道 Ark 的模板与键值。</summary>
    [JsonIgnore] public ReceivedChannelArk? Ark => Data?.Ark;
    /// <summary>频道 Embed；保留各条目的相对顺序。</summary>
    [JsonIgnore] public IReadOnlyList<ReceivedMessageEmbed>? Embeds => Data?.Embeds;
    /// <summary>频道引用，不用 QQ 引用消息元素代替。</summary>
    [JsonIgnore] public ReceivedMessageReference? MessageReference => Data?.MessageReference;
    /// <summary>QQ 消息的嵌套元素；可对应引用内容、聊天记录或并行消息，不把它们合并成一串文本。</summary>
    [JsonIgnore] public IReadOnlyList<GroupMessageElement>? MsgElements => Data?.MsgElements;
    /// <summary>根据 QQ 的显式 message_type 分类；类型缺失或不识别返回 Unknown，不凭字段猜类型。</summary>
    [JsonIgnore] public ReceivedMessageKind Kind => Classify(Data?.MessageType);

    /// <summary>在收到完整原文后显式解析；识别附件消息不要求有非空正文。</summary>
    /// <param name="json">完整的入站信封，可能来自原文事件或强类型通知上的 realJsonstring。</param>
    /// <returns>已识别消息的内容视图；控制帧、表态、其他业务事件和畸形信封返回 null。</returns>
    public static ReceivedMessageChain? Parse(string? json)
    {
        var message = new ReceivedMessageChain { realJsonstring = json };
        return message.Data is null ? null : message;
    }

    /// <inheritdoc/>
    internal override void ReadBody(string? eventType, JsonObject? body)
    {
        Data = null;
        if (body is null) return;
        bool group = eventType is "GROUP_AT_MESSAGE_CREATE" or "GROUP_MESSAGE_CREATE";
        bool channel = eventType is "AT_MESSAGE_CREATE" or "DIRECT_MESSAGE_CREATE" or "MESSAGE_CREATE";
        if (!group && !channel && eventType != "C2C_MESSAGE_CREATE") return;
        Data = new ReceivedMessageContent(body, channel, group);
    }

    /// <summary>识别腾讯已列出的 QQ 消息类型，不合并未知代码。</summary>
    /// <param name="code">消息或嵌套元素的原始 message_type。</param>
    /// <returns>已识别的类型或 Unknown；原整数始终另行保留。</returns>
    internal static ReceivedMessageKind Classify(long? code) => code switch
    {
        0 => ReceivedMessageKind.Ordinary, 3 => ReceivedMessageKind.Ark, 101 => ReceivedMessageKind.Parallel,
        102 => ReceivedMessageKind.ChatHistory, 103 => ReceivedMessageKind.Reference, _ => ReceivedMessageKind.Unknown
    };
}
