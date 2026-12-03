using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>菜单开关；仅用于发送官方字段。</summary>
public sealed class MenuSwitchDefinition
{
    /// <summary>开关唯一标识。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? switch_id { get; set; }

    /// <summary>开关初始状态。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? @default { get; set; }
}
