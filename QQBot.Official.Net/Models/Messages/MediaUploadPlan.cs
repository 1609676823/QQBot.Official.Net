using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">仅包含本次分片 PUT 与确认所需数据的上传计划；不保存完整 HTTP 响应</see>。</summary>
public sealed class MediaUploadPlan
{
    /// <summary>从已通过协议校验的内部接收模型只复制允许交付的字段，不持有原对象。</summary>
    /// <param name="response">内部校验过的结果。</param>
    internal MediaUploadPlan(MediaUploadPlanResponse response)
    {
        UploadId = response.UploadId!;
        BlockSize = response.BlockSize!;
        Parts = Array.AsReadOnly(response.Parts!.Select(part => new MediaPartDestination(part)).ToArray());
        UploadConfig = response.UploadConfig;
    }

    /// <summary>用于确认分片及合并上传的任务 ID；不应写入日志。</summary>
    [JsonIgnore] public string UploadId { get; }

    /// <summary>腾讯下发的默认分片字节数（十进制字符串）。</summary>
    public string BlockSize { get; }

    /// <summary>已通过完整性校验的一组分片，可按 Index 切分并上传；SDK 不访问签名地址。</summary>
    public IReadOnlyList<MediaPartDestination> Parts { get; }

    /// <summary>平台下发的可选并发与重试配置；不含鉴权信息。</summary>
    public MediaUploadConfig? UploadConfig { get; }
}
