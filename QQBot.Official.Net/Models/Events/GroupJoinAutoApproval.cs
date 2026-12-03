using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">平台已自动通过申请时的扩展信息</see>，逐字段读取。</summary>
public sealed class GroupJoinAutoApproval
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupJoinAutoApproval(JsonObject node)
    {
        try
        {
            if (node["strategy_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                StrategyId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>平台使用的审批策略 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("strategy_id")] public string? StrategyId { get; }
}
