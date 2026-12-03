using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">已校验，可用于本会话的富媒体文件；不保存或暴露 HTTP 回执原文</see>。</summary>
public sealed class UploadedConversationMedia
{
    /// <summary>从已通过协议校验的内部接收模型只复制允许交付的字段，不持有原对象。</summary>
    /// <param name="response">内部校验过的结果。</param>
    internal UploadedConversationMedia(ConversationMediaResponse response)
    {
        FileInfo = response.FileInfo!;
        RawUrl = response.RawUrl;
        FileUuid = response.FileUuid;
        Ttl = response.Ttl;
        Id = response.Id;
    }

    /// <summary>file_info，显式供下一次发送使用；不参与二次序列化。</summary>
    [JsonIgnore] public string FileInfo { get; }

    /// <summary>仅部分合并上传获得的短时签名下载地址；不记录、不序列化。</summary>
    [JsonIgnore] public string? RawUrl { get; }

    /// <summary>文件唯一标识。</summary>
    public string? FileUuid { get; }

    /// <summary>文件凭据有效秒数，0 表示可长期使用。</summary>
    public long? Ttl { get; }

    /// <summary>请求直接发送时的新消息 ID。</summary>
    public string? Id { get; }
}
