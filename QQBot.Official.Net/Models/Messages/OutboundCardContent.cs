namespace QQBot.Official.Net.Models.Messages;

/// <summary>QQ 图文卡片的展示内容。</summary>
public sealed class OutboundCardContent
{
    /// <summary>标题，1–50 字符。</summary>
    public string? title { get; set; }
    /// <summary>说明，1–200 字符。</summary>
    public string? description { get; set; }
    /// <summary>HTTPS 跳转地址，最多 1024 字符。</summary>
    public string? url { get; set; }
    /// <summary>HTTPS 图片地址，最多 1024 字符。</summary>
    public string? pic_url { get; set; }
}
