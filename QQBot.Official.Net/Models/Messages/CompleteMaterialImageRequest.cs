using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传">完成素材图片上传</see>。仅序列化要发送的官方字段。</summary>
internal sealed class CompleteMaterialImageRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="upload_id">平台返回的上传任务 ID。</param>
    /// <param name="md5">上传到签名地址所得的 ETag（去掉引号的 MD5）。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    internal CompleteMaterialImageRequest(string upload_id, string md5)
    {
        if (string.IsNullOrWhiteSpace(upload_id)) throw new ArgumentException("缺少上传任务 ID。", nameof(upload_id));
        MediaChecksum.RequireHex(md5, 32, nameof(md5));
        this.upload_id = upload_id;
        this.md5 = md5;
    }

    /// <summary>平台返回的上传任务 ID。</summary>
    public string upload_id { get; }

    /// <summary>上传到签名地址所得的 ETag（去掉引号的 MD5）。</summary>
    public string md5 { get; }
}
