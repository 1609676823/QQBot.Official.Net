using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>菜单配置；仅用于发送官方字段。</summary>
public sealed class MenuDefinition
{
    /// <summary>依展示顺序排列，最多十项。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MenuItemDefinition[]? items { get; set; }
}
