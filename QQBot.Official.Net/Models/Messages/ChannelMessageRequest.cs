using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>子频道及频道私信的发送请求；不包含 QQ 单聊或群特有的 msg_type。</summary>
public sealed class ChannelMessageRequest
{
    /// <summary>文本，可和图片等官方允许的内容组合。</summary>
    public string? content { get; set; }
    /// <summary>Embed 对象（title、prompt、thumbnail、fields 等）。</summary>
    public JsonObject? embed { get; set; }
    /// <summary>Ark 卡片对象（template_id、kv 等）。</summary>
    public JsonObject? ark { get; set; }
    /// <summary>引用消息。</summary>
    public ChannelMessageReference? message_reference { get; set; }
    /// <summary>平台负责转存的图片 URL。</summary>
    public string? image { get; set; }
    /// <summary>被回复的消息 ID。</summary>
    public string? msg_id { get; set; }
    /// <summary>被回复的事件 ID。</summary>
    public string? event_id { get; set; }
    /// <summary>文字子频道可在 Markdown 下附加按键；频道私信不推断同样支持。</summary>
    public OutboundKeyboard? keyboard { get; set; }
    /// <summary>Markdown 正文或模板。</summary>
    public OutboundMarkdown? markdown { get; set; }
}
