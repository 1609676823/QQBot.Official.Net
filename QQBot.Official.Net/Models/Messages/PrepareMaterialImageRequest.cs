using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传">申请素材图片的预签名上传地址</see>。仅序列化要发送的官方字段。</summary>
public sealed class PrepareMaterialImageRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="file_name">带扩展名的文件名。</param>
    /// <param name="file_size">图片大小（字节，最多 10 MiB）。</param>
    /// <param name="content_type">PNG、JPEG、GIF、WebP 图片对应的 MIME 类型。</param>
    /// <param name="md5">完整文件 MD5（32 位十六进制）。</param>
    /// <param name="sha1">完整文件 SHA1（40 位十六进制）。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    public PrepareMaterialImageRequest(string file_name, long file_size, string content_type, string md5, string sha1)
    {
        if (file_size is <= 0 or > 10L * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(file_size));
        if (string.IsNullOrWhiteSpace(file_name)) throw new ArgumentException("缺少带扩展名的图片名称。", nameof(file_name));
        var mime = Path.GetExtension(file_name).ToLowerInvariant() switch
        {
            ".png" => "image/png", ".jpeg" or ".jpg" => "image/jpeg",
            ".gif" => "image/gif", ".webp" => "image/webp", _ => null
        };
        if (mime is null || mime != content_type) throw new ArgumentException("文件扩展名及 MIME 类型须匹配支持的图片格式。", nameof(content_type));
        MediaChecksum.RequireHex(md5, 32, nameof(md5));
        MediaChecksum.RequireHex(sha1, 40, nameof(sha1));
        this.file_name = file_name;
        this.file_size = file_size;
        this.content_type = content_type;
        this.md5 = md5;
        this.sha1 = sha1;
    }

    /// <summary>带扩展名的文件名。</summary>
    public string file_name { get; }

    /// <summary>图片大小（字节，最多 10 MiB）。</summary>
    public long file_size { get; }

    /// <summary>PNG、JPEG、GIF、WebP 图片对应的 MIME 类型。</summary>
    public string content_type { get; }

    /// <summary>完整文件 MD5（32 位十六进制）。</summary>
    public string md5 { get; }

    /// <summary>完整文件 SHA1（40 位十六进制）。</summary>
    public string sha1 { get; }
}
