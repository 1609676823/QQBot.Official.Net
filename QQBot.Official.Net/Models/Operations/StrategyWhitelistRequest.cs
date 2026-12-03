using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>策略白名单变更；仅用于发送官方字段。</summary>
public sealed class StrategyWhitelistRequest
{
    /// <summary>add 或 del。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>以字符串表示的 QQ 号码列表，最多一万项。</summary>
    public string[] whitelist_users { get; set; } = [];
}
