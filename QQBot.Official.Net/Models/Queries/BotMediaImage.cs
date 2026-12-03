using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>的嵌套数据（BotMediaImage），与根响应共享一次 JSON 解析。</summary>
public sealed class BotMediaImage
{
    /// <summary>有效图片的素材 ID，可供后续删除时使用。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("image_id")] public string? ImageId { get; private set; }

    /// <summary>消息 Markdown 中引用该图片的 qqbot-media:// 链接。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("url")] public string? Url { get; private set; }

    /// <summary>该图片上传时的文件名（含扩展名）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("file_name")] public string? FileName { get; private set; }

    /// <summary>临时 COS 预签名预览链接，供发送前自查，不应写入日志或持久化。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("preview_url")] public string? PreviewUrl { get; private set; }

    /// <summary>图片上传时间，Unix 时间戳，单位秒。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("created_at")] public long? CreatedAt { get; private set; }

    /// <summary>图片当前的到期时间，Unix 时间戳，单位秒；被消息引用后可顺延。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("expires_at")] public long? ExpiresAt { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 BotMediaImage。</returns>
    internal static BotMediaImage FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new BotMediaImage();
        try
        {
            if (fields["image_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ImageId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["url"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Url = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["file_name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.FileName = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["preview_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.PreviewUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["created_at"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.CreatedAt = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["expires_at"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.ExpiresAt = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
