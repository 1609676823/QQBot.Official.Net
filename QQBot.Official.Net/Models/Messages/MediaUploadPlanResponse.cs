using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">分片上传任务与签名地址</see>；不得在日志中输出原始内容。</summary>
internal sealed class MediaUploadPlanResponse : OperationResponse
{
    /// <summary>上传任务 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("upload_id")] public string? UploadId { get; private set; }

    /// <summary>默认分块字节数（协议字符串）；缺失或错型时为 null。</summary>
    [JsonPropertyName("block_size")] public string? BlockSize { get; private set; }

    /// <summary>须由调用方上传的分片清单；缺失或错型时为 null。</summary>
    [JsonPropertyName("parts")] public IReadOnlyList<MediaUploadPart>? Parts { get; private set; }

    /// <summary>平台下发的上传配置；缺失或错型时为 null。</summary>
    [JsonPropertyName("upload_config")] public MediaUploadConfig? UploadConfig { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        UploadId = null;
        BlockSize = null;
        Parts = null;
        UploadConfig = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["upload_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                UploadId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["block_size"] is JsonValue field && field.TryGetValue<string>(out var value))
                BlockSize = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["parts"] is JsonArray array)
            {
                var parts = new List<MediaUploadPart>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) parts.Add(new MediaUploadPart(entry));
                    }
                    catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
                }
                Parts = parts.AsReadOnly();
            }
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["upload_config"] is JsonObject entry) UploadConfig = new MediaUploadConfig(entry);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(UploadId) && long.TryParse(BlockSize, NumberStyles.None, CultureInfo.InvariantCulture, out var size) && size > 0 &&
            Parts is { Count: > 0 } && Parts.All(part => part.IsUsable && part.Index < Parts.Count) &&
            Parts.Select(part => part.Index).Distinct().Count() == Parts.Count &&
            root is JsonObject envelope && envelope["parts"] is JsonArray rawParts && rawParts.Count == Parts.Count;
    }

    /// <summary>按平台的分块大小核对本次文件：每个序号对应一个完整块，末块可短于默认块。清单顺序不影响校验。</summary>
    /// <param name="fileBytes">申请上传的实际文件字节数。</param>
    /// <returns>分片从零开始，不缺块、不重叠，且恰好覆盖文件时为 true。</returns>
    internal bool CoversFile(long fileBytes)
    {
        if (!IsSuccess || fileBytes <= 0 || Parts is null ||
            !long.TryParse(BlockSize, NumberStyles.None, CultureInfo.InvariantCulture, out long blockBytes) || blockBytes <= 0)
            return false;

        long lastIndex = (fileBytes - 1) / blockBytes;
        if (Parts.Count - 1L != lastIndex) return false;
        long lastBytes = (fileBytes - 1) % blockBytes + 1;
        foreach (var part in Parts)
        {
            long expected = part.Index == lastIndex ? lastBytes : blockBytes;
            if (!long.TryParse(part.BlockSize, NumberStyles.None, CultureInfo.InvariantCulture, out long actual) || actual != expected)
                return false;
        }
        return true;
    }
}
