using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>的响应。完整正文由基类保留。</summary>
public sealed class BotMediaImagesResponse : QueryResponse
{
    /// <summary>本页仍有效的图片，按上传时间倒序排列。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("images")] public IReadOnlyList<BotMediaImage>? Images { get; private set; }

    /// <summary>下一页游标，为空表示末页。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next_cursor")] public string? NextCursor { get; private set; }

    /// <summary>机器人当前有效的图片总数，不限于本页。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("total")] public long? Total { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Images = null;
        NextCursor = null;
        Total = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["images"] is JsonArray array)
            {
                var items = new List<BotMediaImage>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(BotMediaImage.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Images = items;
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
            if (fields?["total"] is JsonValue field && field.TryGetValue<long>(out var value))
                Total = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Images != null;
    }
}
