namespace QQBot.Official.Net.Models.Messages;

/// <summary>引用其他消息。引用的 ID 并非要被动回复的 msg_id。</summary>
public class OutboundReference
{
    /// <summary>被引用的消息或引用索引。</summary>
    public string? message_id { get; set; }
}
