using System.Globalization;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html">确认一片已上传的数据</see>。仅序列化要发送的官方字段。</summary>
public sealed class MediaUploadPartFinishRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="upload_id">平台返回的上传任务 ID。</param>
    /// <param name="part_index">预上传回执里的分片序号，从零起。</param>
    /// <param name="block_size">本片实际字节数的十进制字符串。</param>
    /// <param name="md5">本片 MD5（32 位十六进制）。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    public MediaUploadPartFinishRequest(string upload_id, int part_index, string block_size, string md5)
    {
        if (string.IsNullOrWhiteSpace(upload_id)) throw new ArgumentException("缺少上传任务 ID。", nameof(upload_id));
        if (part_index < 0) throw new ArgumentOutOfRangeException(nameof(part_index));
        if (!long.TryParse(block_size, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) || bytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(block_size));
        MediaChecksum.RequireHex(md5, 32, nameof(md5));
        this.upload_id = upload_id;
        this.part_index = part_index;
        this.block_size = block_size;
        this.md5 = md5;
    }

    /// <summary>平台返回的上传任务 ID。</summary>
    public string upload_id { get; }

    /// <summary>预上传回执里的分片序号，从零起。</summary>
    public int part_index { get; }

    /// <summary>本片实际字节数的十进制字符串。</summary>
    public string block_size { get; }

    /// <summary>本片 MD5（32 位十六进制）。</summary>
    public string md5 { get; }
}
