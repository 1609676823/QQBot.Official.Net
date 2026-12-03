using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>指令面板配置；仅用于发送官方字段。</summary>
public sealed class BotPanelDefinition
{
    /// <summary>指令面板元素，最多二十项。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PanelItemDefinition[]? items { get; set; }

    /// <summary>开发者备注，不对用户展示。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? remark { get; set; }

    /// <summary>面板版本号。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? version { get; set; }
}
