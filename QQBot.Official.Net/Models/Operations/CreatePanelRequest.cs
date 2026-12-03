using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>指令面板创建请求；仅用于发送官方字段。</summary>
public sealed class CreatePanelRequest
{
    /// <summary>生效场景：c2c、group、channel 或 dm。</summary>
    public string scope { get; set; } = string.Empty;

    /// <summary>all 或 specific。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? target_type { get; set; }

    /// <summary>指定的单聊用户。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? user_openids { get; set; }

    /// <summary>指定的群。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? group_openids { get; set; }

    /// <summary>完整指令面板配置。</summary>
    public BotPanelDefinition panel { get; set; } = null!;
}
