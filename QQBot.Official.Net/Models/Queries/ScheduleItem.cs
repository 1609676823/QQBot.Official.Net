using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>的嵌套数据（ScheduleItem），与根响应共享一次 JSON 解析。</summary>
public sealed class ScheduleItem
{
    /// <summary>频道日程 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>日程名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>日程描述。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("description")] public string? Description { get; private set; }

    /// <summary>日程开始时间的毫秒时间戳，按协议保留数字字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("start_timestamp")] public string? StartTimestamp { get; private set; }

    /// <summary>日程结束时间的毫秒时间戳，按协议保留数字字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("end_timestamp")] public string? EndTimestamp { get; private set; }

    /// <summary>创建日程的频道成员。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("creator")] public ScheduleCreator? Creator { get; private set; }

    /// <summary>日程开始时跳转到的子频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("jump_channel_id")] public string? JumpChannelId { get; private set; }

    /// <summary>平台的日程提醒类型，按官方 RemindType 保留字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("remind_type")] public string? RemindType { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 ScheduleItem。</returns>
    internal static ScheduleItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new ScheduleItem();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["description"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Description = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["start_timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.StartTimestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["end_timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.EndTimestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["creator"] is JsonObject child)
                item.Creator = ScheduleCreator.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["jump_channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.JumpChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["remind_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.RemindType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
