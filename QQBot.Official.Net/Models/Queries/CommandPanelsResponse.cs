using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的响应。完整正文由基类保留。</summary>
public sealed class CommandPanelsResponse : QueryResponse
{
    /// <summary>面板记录列表，按设置时间倒序排列。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("records")] public IReadOnlyList<MenuPanelRecord>? Records { get; private set; }

    /// <summary>下一页游标。空串表示已到最后一页，无更多数据。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next_cursor")] public string? NextCursor { get; private set; }

    /// <summary>是否已拉取到最后一页。true 表示无更多数据。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("is_end")] public bool? IsEnd { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Records = null;
        NextCursor = null;
        IsEnd = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["records"] is JsonArray array)
            {
                var items = new List<MenuPanelRecord>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(MenuPanelRecord.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Records = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["next_cursor"] is JsonValue field && field.TryGetValue<string>(out var value))
                NextCursor = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["is_end"] is JsonValue field && field.TryGetValue<bool>(out var value))
                IsEnd = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Records != null;
    }
}
