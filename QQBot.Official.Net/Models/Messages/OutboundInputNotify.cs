namespace QQBot.Official.Net.Models.Messages;

/// <summary>QQ 单聊输入状态，不适用于群。</summary>
public sealed class OutboundInputNotify
{
    /// <summary>输入状态类型（1）。</summary>
    public int input_type { get; set; }
    /// <summary>可选持续秒数；提供时为 1–60。</summary>
    public int? input_second { get; set; }
}
