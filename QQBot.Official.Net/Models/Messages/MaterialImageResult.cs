using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传">完成素材上传后可供消息引用的图片；不保留原始回执</see>。</summary>
public sealed class MaterialImageResult
{
    /// <summary>从已通过协议校验的内部接收模型只复制允许交付的字段，不持有原对象。</summary>
    /// <param name="response">内部校验过的结果。</param>
    internal MaterialImageResult(CompleteMaterialImageResponse response)
    {
        ImageId = response.ImageId!;
        Url = response.Url!;
        Ttl = response.Ttl;
        PreviewUrl = response.PreviewUrl;
    }

    /// <summary>后续查询、删除使用的图片 ID。</summary>
    public string ImageId { get; }

    /// <summary>qqbot-media 引用，仅用于所属机器人发送 Markdown 时使用。</summary>
    [JsonIgnore] public string Url { get; }

    /// <summary>素材滑动有效期（秒）。</summary>
    public long? Ttl { get; }

    /// <summary>短时签名预览链接；不序列化、不持久化。</summary>
    [JsonIgnore] public string? PreviewUrl { get; }
}
