using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套数据（GroupMuteRecurringRule），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupMuteRecurringRule
{
    /// <summary>该周期性禁言任务的 ID，用来区分同群的多条规则。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("task_id")] public string? TaskId { get; private set; }

    /// <summary>生效星期几列表，取值 1~7（1=周一，7=周日），可多选。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("weekdays")] public IReadOnlyList<long>? Weekdays { get; private set; }

    /// <summary>时段开始时间，格式 HH:mm（北京时间）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("start_time")] public string? StartTime { get; private set; }

    /// <summary>时段结束时间，格式 HH:mm（北京时间）；若小于 start_time 表示跨天到次日。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("end_time")] public string? EndTime { get; private set; }

    /// <summary>此规则是否启用。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("enabled")] public bool? Enabled { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupMuteRecurringRule。</returns>
    internal static GroupMuteRecurringRule FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupMuteRecurringRule();
        try
        {
            if (fields["task_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.TaskId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["weekdays"] is JsonArray array)
            {
                var items = new List<long>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<long>(out var value))
                            items.Add(Convert.ToInt64(value, CultureInfo.InvariantCulture));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.Weekdays = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["start_time"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.StartTime = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["end_time"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.EndTime = Convert.ToString(value, CultureInfo.InvariantCulture);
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
