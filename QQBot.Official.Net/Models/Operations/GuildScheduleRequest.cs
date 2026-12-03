using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html">创建或更新日程所需的外层对象</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildScheduleRequest
{
    /// <summary>本次写入的日程。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GuildScheduleInput? schedule { get; set; }
}
