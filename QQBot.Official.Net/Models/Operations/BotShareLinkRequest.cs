using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>分享链接请求；仅用于发送官方字段。</summary>
public sealed class BotShareLinkRequest
{
    /// <summary>添加好友后回传的数据，最长 32 个字符。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? callback_data { get; set; }
}
