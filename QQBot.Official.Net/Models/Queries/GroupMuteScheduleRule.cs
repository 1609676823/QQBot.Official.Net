using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套数据（GroupMuteScheduleRule），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupMuteScheduleRule
{
    /// <summary>该次定时禁言任务的 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("task_id")] public string? TaskId { get; private set; }

    /// <summary>禁言开始时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("start_at")] public string? StartAt { get; private set; }

    /// <summary>禁言结束时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("end_at")] public string? EndAt { get; private set; }

    /// <summary>此规则是否启用。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("enabled")] public bool? Enabled { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupMuteScheduleRule。</returns>
    internal static GroupMuteScheduleRule FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupMuteScheduleRule();
        try
        {
            if (fields["task_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.TaskId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["start_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.StartAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["end_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.EndAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["enabled"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Enabled = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
