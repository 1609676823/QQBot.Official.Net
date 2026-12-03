using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html">音频播放控制命令</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class ChannelAudioControlRequest
{
    /// <summary>开始播放时的音频地址。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? audio_url { get; set; }

    /// <summary>开始播放时的可选状态文本。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? text { get; set; }

    /// <summary>播放动作：开始 0、暂停 1、继续 2、停止 3。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? status { get; set; }
}
