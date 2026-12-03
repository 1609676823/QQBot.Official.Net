using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>的嵌套数据（ScheduleCreator），与根响应共享一次 JSON 解析。</summary>
public sealed class ScheduleCreator
{
    /// <summary>日程创建者的频道用户资料；日程不保证提供完整成员信息。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("user")] public ScheduleCreatorUser? User { get; private set; }

    /// <summary>该用户在频道内的昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("nick")] public string? Nick { get; private set; }

    /// <summary>该成员所属的频道身份组 ID 列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("roles")] public IReadOnlyList<string>? Roles { get; private set; }

    /// <summary>该成员加入频道的时间，保留 ISO 8601 字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 ScheduleCreator。</returns>
    internal static ScheduleCreator FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new ScheduleCreator();
        try
        {
            if (fields["user"] is JsonObject child)
                item.User = ScheduleCreatorUser.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["nick"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Nick = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["roles"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.Roles = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
