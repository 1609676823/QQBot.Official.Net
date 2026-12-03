using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>Markdown 正文或模板及其参数；不替调用者转换 QQ 的 Markdown 语法。</summary>
public sealed class OutboundMarkdown
{
    /// <summary>原始 Markdown。</summary>
    public string? content { get; set; }
    /// <summary>自定义模板标识。</summary>
    public string? custom_template_id { get; set; }
    /// <summary>平台模板编号。</summary>
    public int? template_id { get; set; }
    /// <summary>模板参数条目（key、values）。</summary>
    public JsonObject[]? @params { get; set; }
    /// <summary>是否要求平台核验转存图像。</summary>
    public bool? force_verify_image_resource { get; set; }
}
