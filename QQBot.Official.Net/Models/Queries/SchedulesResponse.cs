using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>的响应。完整正文由基类保留。</summary>
public sealed class SchedulesResponse : QueryResponse
{
    /// <summary>按该次时间条件返回的子频道日程；since 是时间过滤条件，不是分页游标。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("schedules")] public IReadOnlyList<ScheduleItem>? Schedules { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Schedules = null;

        try
        {
            if ((root as JsonArray ?? (root as JsonObject)?["schedules"] as JsonArray) is { } array)
            {
                var items = new List<ScheduleItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(ScheduleItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Schedules = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Schedules is not null;
    }
}
