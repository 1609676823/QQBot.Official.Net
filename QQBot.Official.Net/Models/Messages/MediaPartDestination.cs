using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">一个已校验的分片目标；不携带响应对象或 QQBot 令牌</see>。</summary>
public sealed class MediaPartDestination
{
    /// <summary>从已通过协议校验的内部接收模型只复制允许交付的字段，不持有原对象。</summary>
    /// <param name="response">内部校验过的结果。</param>
    internal MediaPartDestination(MediaUploadPart response)
    {
        Index = response.Index!.Value;
        BlockSize = response.BlockSize!;
        PresignedUrl = response.PresignedUrl!;
    }

    /// <summary>从零起的分片序号。</summary>
    public long Index { get; }

    /// <summary>此分片的字节数（十进制字符串）。</summary>
    public string BlockSize { get; }

    /// <summary>仅供本次上传用于 PUT 的 HTTPS 签名地址；禁止添加 QQBot 令牌或写入日志。</summary>
    [JsonIgnore] public string PresignedUrl { get; }
}
