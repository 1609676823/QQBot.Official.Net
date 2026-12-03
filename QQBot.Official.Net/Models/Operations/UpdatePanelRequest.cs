using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>指令面板更新请求；仅用于发送官方字段。</summary>
public sealed class UpdatePanelRequest
{
    /// <summary>替换后的面板配置，不修改面板关联对象。</summary>
    public BotPanelDefinition panel { get; set; } = null!;
}
