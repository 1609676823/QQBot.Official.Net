using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>面板关联对象变更；仅用于发送官方字段。</summary>
public sealed class PanelTargetsRequest
{
    /// <summary>add 或 del。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>待关联或移除的用户。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? user_openids { get; set; }

    /// <summary>待关联或移除的群。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? group_openids { get; set; }
}
