using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedule.html">获取日程详情</see>的响应。完整正文由基类保留。</summary>
public sealed class ScheduleResponse : QueryResponse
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

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Id = null;
        Name = null;
        Description = null;
        StartTimestamp = null;
        EndTimestamp = null;
        Creator = null;
        JumpChannelId = null;
        RemindType = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["description"] is JsonValue field && field.TryGetValue<string>(out var value))
                Description = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["start_timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                StartTimestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["end_timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                EndTimestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["creator"] is JsonObject child)
                Creator = ScheduleCreator.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["jump_channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                JumpChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["remind_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                RemindType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(Id);
    }
}
