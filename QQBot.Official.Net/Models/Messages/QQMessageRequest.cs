namespace QQBot.Official.Net.Models.Messages;

/// <summary>单聊与群的发送请求；不带 msg_id 或 event_id 表示主动发送。</summary>
public sealed class QQMessageRequest
{
    /// <summary>0 文本、2 Markdown、6 单聊输入状态、7 富媒体、8 图文卡片。</summary>
    public int msg_type { get; set; }
    /// <summary>普通文本正文。</summary>
    public string? content { get; set; }
    /// <summary>Markdown 正文或模板。</summary>
    public OutboundMarkdown? markdown { get; set; }
    /// <summary>可选键盘。</summary>
    public OutboundKeyboard? keyboard { get; set; }
    /// <summary>原来信的消息 ID。</summary>
    public string? msg_id { get; set; }
    /// <summary>原派发事件的信封 ID，与 msg_id 互斥。</summary>
    public string? event_id { get; set; }
    /// <summary>回复序号；省略时由平台使用默认值。</summary>
    public int? msg_seq { get; set; }
    /// <summary>已上传富媒体。</summary>
    public OutboundMedia? media { get; set; }
    /// <summary>引用消息。</summary>
    public OutboundReference? message_reference { get; set; }
    /// <summary>仅单聊：互动召回，不能和被动回复同时启用。</summary>
    public bool? is_wakeup { get; set; }
    /// <summary>图文卡片。</summary>
    public OutboundCard? card { get; set; }
    /// <summary>仅单聊：输入状态。</summary>
    public OutboundInputNotify? input_notify { get; set; }
}
