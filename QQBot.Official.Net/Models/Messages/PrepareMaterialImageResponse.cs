using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传">素材图片预签名上传任务</see>；不得在日志中输出原始内容。</summary>
internal sealed class PrepareMaterialImageResponse : OperationResponse
{
    /// <summary>上传任务 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("upload_id")] public string? UploadId { get; private set; }

    /// <summary>调用方直接 PUT 图片字节的 HTTPS 签名地址，不应记录；缺失或错型时为 null。</summary>
    [JsonPropertyName("presigned_url")] public string? PresignedUrl { get; private set; }

    /// <summary>签名地址有效期（秒）；缺失或错型时为 null。</summary>
    [JsonPropertyName("expires_in")] public long? ExpiresIn { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        UploadId = null;
        PresignedUrl = null;
        ExpiresIn = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["upload_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                UploadId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["presigned_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                PresignedUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["expires_in"] is JsonValue field && field.TryGetValue<long>(out var value))
                ExpiresIn = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(UploadId) && Uri.TryCreate(PresignedUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https" && !string.IsNullOrEmpty(uri.Host) && ExpiresIn > 0;
    }
}
