namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/rich-media.html">QQ 富媒体上传</see>的四种文件类型。发送时提交该会话已取得的 file_info，不再上传。</summary>
public enum MessageMediaKind
{
    /// <summary>图片文件。</summary>
    Image = 1,
    /// <summary>视频文件。</summary>
    Video = 2,
    /// <summary>语音文件。</summary>
    Voice = 3,
    /// <summary>普通文件。</summary>
    File = 4
}
