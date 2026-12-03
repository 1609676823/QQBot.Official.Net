namespace QQBot.Official.Net.Models.Messages;

/// <summary>QQ 图文卡片。</summary>
public sealed class OutboundCard
{
    /// <summary>图文卡片为 tuwen。</summary>
    public string? type { get; set; }
    /// <summary>卡片的标题、说明、链接与配图。</summary>
    public OutboundCardContent? content { get; set; }
}
