namespace QQBot.Official.Net.Models.Messages;

/// <summary>一条出站消息所用的表示方式；不会把发送不出的元素自动拆成多条。</summary>
public enum MessageFormat
{
    /// <summary>由明确的段类型选择可以无损表达整条消息的协议字段；单纯文字保持普通文本。</summary>
    Auto,
    /// <summary>只使用普通正文和此场景允许的正文内嵌标记。</summary>
    Text,
    /// <summary>使用原生 Markdown 正文，或调用方显式给出的 Markdown 模板。</summary>
    Markdown
}
