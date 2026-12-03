namespace QQBot.Official.Net.Models.Messages;

/// <summary>QQ 群或单聊富媒体，使用同种会话的上传回执。</summary>
public sealed class OutboundMedia
{
    /// <summary>上传后平台交付的文件信息。</summary>
    public string? file_info { get; set; }
}
