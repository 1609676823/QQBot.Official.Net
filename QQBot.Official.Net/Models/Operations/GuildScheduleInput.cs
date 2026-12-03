using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html">频道日程可写字段，不包含只读的 id 或 creator</see>。仅用于发送，不持有响应原文。</summary>
public sealed class GuildScheduleInput
{
    /// <summary>日程名称。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>日程描述。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? description { get; set; }

    /// <summary>开始时间，Unix 毫秒数字字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? start_timestamp { get; set; }

    /// <summary>结束时间，Unix 毫秒数字字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? end_timestamp { get; set; }

    /// <summary>跳转子频道 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? jump_channel_id { get; set; }

    /// <summary>提醒类型数字字符串，0 至 5。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? remind_type { get; set; }
}
