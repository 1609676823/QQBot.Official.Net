using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>一级菜单项；仅用于发送官方字段。</summary>
public sealed class MenuItemDefinition
{
    /// <summary>按钮名称。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>switch、send_message、link 或 menu。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? type { get; set; }

    /// <summary>最多五个子菜单项。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MenuSubItemDefinition[]? sub_menu_items { get; set; }

    /// <summary>点击后填入输入框的内容。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? send_message { get; set; }

    /// <summary>HTTPS 跳转地址。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? link { get; set; }

    /// <summary>开关的标识和初始状态。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MenuSwitchDefinition? @switch { get; set; }
}
