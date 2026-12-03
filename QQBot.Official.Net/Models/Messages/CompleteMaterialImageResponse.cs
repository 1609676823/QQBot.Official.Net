using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传">可引用的 Markdown 素材图片</see>；不得在日志中输出原始内容。</summary>
internal sealed class CompleteMaterialImageResponse : OperationResponse
{
    /// <summary>后续查询和删除使用的图片 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("image_id")] public string? ImageId { get; private set; }

    /// <summary>图片 Markdown 引用地址，不应记录；缺失或错型时为 null。</summary>
    [JsonPropertyName("url")] public string? Url { get; private set; }

    /// <summary>滑动有效期（秒）；缺失或错型时为 null。</summary>
    [JsonPropertyName("ttl")] public long? Ttl { get; private set; }

    /// <summary>临时预览地址，不应记录或持久化；缺失或错型时为 null。</summary>
    [JsonPropertyName("preview_url")] public string? PreviewUrl { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        ImageId = null;
        Url = null;
        Ttl = null;
        PreviewUrl = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["image_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ImageId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["url"] is JsonValue field && field.TryGetValue<string>(out var value))
                Url = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["ttl"] is JsonValue field && field.TryGetValue<long>(out var value))
                Ttl = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["preview_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                PreviewUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(ImageId) && Uri.TryCreate(Url, UriKind.Absolute, out var uri) && uri.Scheme == "qqbot-media" && uri.Host == "image" && uri.AbsolutePath.StartsWith("/v1/", StringComparison.Ordinal) && uri.AbsolutePath.Length > 4;
    }
}
