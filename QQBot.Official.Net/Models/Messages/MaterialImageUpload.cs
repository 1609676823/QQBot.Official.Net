using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传">素材图片的短时上传任务；只交付完成操作所需的字段，不暴露 HTTP 原文</see>。</summary>
public sealed class MaterialImageUpload
{
    /// <summary>从已通过协议校验的内部接收模型只复制允许交付的字段，不持有原对象。</summary>
    /// <param name="response">内部校验过的结果。</param>
    /// <param name="contentType">本次申请使用的内容类型。</param>
    internal MaterialImageUpload(PrepareMaterialImageResponse response, string contentType)
    {
        UploadId = response.UploadId!;
        PresignedUrl = response.PresignedUrl!;
        ContentType = contentType;
        ExpiresIn = response.ExpiresIn!.Value;
    }

    /// <summary>素材上传任务 ID，用于后续确认。</summary>
    [JsonIgnore] public string UploadId { get; }

    /// <summary>仅供本次 PUT 的 HTTPS 签名地址；不附 QQBot 令牌、不记录。</summary>
    [JsonIgnore] public string PresignedUrl { get; }

    /// <summary>向签名地址 PUT 时所需的 Content-Type，取自本次申请。</summary>
    public string ContentType { get; }

    /// <summary>预签名地址的有效秒数。</summary>
    public long ExpiresIn { get; }
}
