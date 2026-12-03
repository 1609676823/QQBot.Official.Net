using System.Globalization;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">申请分片上传的请求</see>。仅序列化要发送的官方字段。</summary>
public sealed class MediaUploadPrepareRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="file_type">媒体类型：1 图片、2 视频、3 语音、4 文件。</param>
    /// <param name="file_size">文件字节数的十进制字符串。</param>
    /// <param name="file_name">带扩展名的文件名。</param>
    /// <param name="md5">完整文件 MD5（32 位十六进制）。</param>
    /// <param name="sha1">完整文件 SHA1（40 位十六进制）。</param>
    /// <param name="md5_10m">文件前 10002432 字节的 MD5，小于该长度时为整文件的 MD5。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    public MediaUploadPrepareRequest(int file_type, string file_size, string file_name, string md5, string sha1, string md5_10m)
    {
        if (file_type is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(file_type));
        if (!long.TryParse(file_size, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) || bytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(file_size));
        if (string.IsNullOrWhiteSpace(file_name)) throw new ArgumentException("必须提供文件名。", nameof(file_name));
        MediaChecksum.RequireHex(md5, 32, nameof(md5));
        MediaChecksum.RequireHex(sha1, 40, nameof(sha1));
        MediaChecksum.RequireHex(md5_10m, 32, nameof(md5_10m));
        this.file_type = file_type;
        this.file_size = file_size;
        FileBytes = bytes;
        this.file_name = file_name;
        this.md5 = md5;
        this.sha1 = sha1;
        this.md5_10m = md5_10m;
    }

    /// <summary>媒体类型：1 图片、2 视频、3 语音、4 文件。</summary>
    public int file_type { get; }

    /// <summary>文件字节数的十进制字符串。</summary>
    public string file_size { get; }

    /// <summary>用于核对群端点的限额及返回的分片覆盖范围，不是请求字段。</summary>
    internal long FileBytes { get; }

    /// <summary>带扩展名的文件名。</summary>
    public string file_name { get; }

    /// <summary>完整文件 MD5（32 位十六进制）。</summary>
    public string md5 { get; }

    /// <summary>完整文件 SHA1（40 位十六进制）。</summary>
    public string sha1 { get; }

    /// <summary>文件前 10002432 字节的 MD5，小于该长度时为整文件的 MD5。</summary>
    public string md5_10m { get; }
}
