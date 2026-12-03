using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>面板元素；仅用于发送官方字段。</summary>
public sealed class PanelItemDefinition
{
    /// <summary>面板元素名称。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>元素说明。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? desc { get; set; }

    /// <summary>command 或 link。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? type { get; set; }

    /// <summary>是否仅对管理员开放。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? only_admin { get; set; }

    /// <summary>点击后的 HTTPS 地址。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? link { get; set; }
}
