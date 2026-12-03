using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>全局菜单修改请求；仅用于发送官方字段。</summary>
public sealed class BotMenuRequest
{
    /// <summary>完整菜单配置；传入时替换原菜单。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MenuDefinition? menu { get; set; }
}
