using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>二级菜单项；仅用于发送官方字段。</summary>
public sealed class MenuSubItemDefinition
{
    /// <summary>二级菜单的名称。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>send_message 或 link。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? type { get; set; }

    /// <summary>填入输入框的文本。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? send_message { get; set; }

    /// <summary>HTTPS 跳转地址。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? link { get; set; }
}
