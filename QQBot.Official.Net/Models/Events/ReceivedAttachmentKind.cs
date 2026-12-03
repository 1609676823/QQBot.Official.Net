namespace QQBot.Official.Net.Models.Events;

/// <summary>只按附件实际声明的 content_type 分类；原 MIME/协议字符串仍可读取。</summary>
public enum ReceivedAttachmentKind
{
    /// <summary>仅有地址、没有 MIME，或当前不识别的类型；不通过下载或扩展名猜测。</summary>
    Unknown,
    /// <summary>图片（image/*）。</summary>
    Image,
    /// <summary>视频（video/*）。</summary>
    Video,
    /// <summary>语音或音频（voice、audio/*）。</summary>
    Voice,
    /// <summary>文件（file 或 application/octet-stream）。</summary>
    File
}
