namespace QQBot.Official.Net.Models.Events;

/// <summary>QQ 来信或其嵌套元素的类型。与发送接口的 msg_type 不同，勿用于构造出站请求。</summary>
public enum ReceivedMessageKind
{
    /// <summary>未提供类型、频道无此字段，或遇到 SDK 尚未识别的值。</summary>
    Unknown = -1,
    /// <summary>普通消息（0）；仍可能携带附件，不能由 0 断定纯文本。</summary>
    Ordinary = 0,
    /// <summary>QQ 结构化卡片消息。</summary>
    Ark = 3,
    /// <summary>并行消息；嵌套元素保留原顺序。</summary>
    Parallel = 101,
    /// <summary>聊天记录。</summary>
    ChatHistory = 102,
    /// <summary>引用消息；子元素可能表示被引用内容。</summary>
    Reference = 103
}
