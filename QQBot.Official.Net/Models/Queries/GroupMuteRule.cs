using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套数据（GroupMuteRule），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupMuteRule
{
    /// <summary>全员禁言模式：none 未开启，always 始终禁言，schedule 定时禁言(定时和周期性)。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("mode")] public string? Mode { get; private set; }

    /// <summary>定时禁言规则列表（可包含多条）。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("schedule_rules")] public IReadOnlyList<GroupMuteScheduleRule>? ScheduleRules { get; private set; }

    /// <summary>周期禁言规则列表（可包含多条）。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("recurring_rules")] public IReadOnlyList<GroupMuteRecurringRule>? RecurringRules { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupMuteRule。</returns>
    internal static GroupMuteRule FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupMuteRule();
        try
        {
            if (fields["mode"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Mode = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["schedule_rules"] is JsonArray array)
            {
                var items = new List<GroupMuteScheduleRule>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupMuteScheduleRule.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.ScheduleRules = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["recurring_rules"] is JsonArray array)
            {
                var items = new List<GroupMuteRecurringRule>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupMuteRecurringRule.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.RecurringRules = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
