using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html">音频控制</see>及上、下麦返回的空对象；无正文与空对象不混用。</summary>
public sealed class ChannelAudioAcknowledgement : OperationResponse
{
    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root) => root is JsonObject obj && obj.Count == 0;
}
