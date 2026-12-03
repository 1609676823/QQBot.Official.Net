using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群消息附件元数据（读取不触发下载）</see>，逐字段读取。</summary>
public sealed class GroupMessageAttachment
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageAttachment(JsonObject node)
    {
        try
        {
            if (node["url"] is JsonValue field && field.TryGetValue<string>(out var value))
                Url = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["filename"] is JsonValue field && field.TryGetValue<string>(out var value))
                Filename = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["width"] is JsonValue field && field.TryGetValue<long>(out var value))
                Width = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["height"] is JsonValue field && field.TryGetValue<long>(out var value))
                Height = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["size"] is JsonValue field && field.TryGetValue<long>(out var value))
                Size = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["content_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                ContentType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["voice_wav_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                VoiceWavUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["asr_refer_text"] is JsonValue field && field.TryGetValue<string>(out var value))
                AsrReferText = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>附件地址，可能含签名；供调用方显式读取，不参与普通序列化。</summary>
    [JsonIgnore, JsonPropertyName("url")] public string? Url { get; }

    /// <summary>文件名；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("filename")] public string? Filename { get; }

    /// <summary>图片宽度（像素）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("width")] public long? Width { get; }

    /// <summary>图片高度（像素）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("height")] public long? Height { get; }

    /// <summary>文件大小（字节）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("size")] public long? Size { get; }

    /// <summary>附件内容类型；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("content_type")] public string? ContentType { get; }

    /// <summary>语音转换后的 WAV 地址，可能含签名，仅供显式读取。</summary>
    [JsonIgnore, JsonPropertyName("voice_wav_url")] public string? VoiceWavUrl { get; }

    /// <summary>语音识别参考正文；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("asr_refer_text")] public string? AsrReferText { get; }

    /// <summary>对声明的 content_type 分类。频道仅给 URL 或遇到未知类型时为 Unknown，绝不下载后猜测。</summary>
    [JsonIgnore]
    public ReceivedAttachmentKind Kind
    {
        get
        {
            var type = ContentType;
            if (type is null) return ReceivedAttachmentKind.Unknown;
            if (type.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) return ReceivedAttachmentKind.Image;
            if (type.StartsWith("video/", StringComparison.OrdinalIgnoreCase)) return ReceivedAttachmentKind.Video;
            if (type.Equals("voice", StringComparison.OrdinalIgnoreCase) || type.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                return ReceivedAttachmentKind.Voice;
            if (type.Equals("file", StringComparison.OrdinalIgnoreCase) || type.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
                return ReceivedAttachmentKind.File;
            return ReceivedAttachmentKind.Unknown;
        }
    }
}
