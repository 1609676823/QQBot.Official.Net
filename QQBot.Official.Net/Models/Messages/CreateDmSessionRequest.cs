using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#创建私信会话">创建频道私信会话</see>。仅序列化要发送的官方字段。</summary>
internal sealed class CreateDmSessionRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="recipient_id">收件用户 ID。</param>
    /// <param name="source_guild_id">双方共同的来源频道 ID。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    internal CreateDmSessionRequest(string recipient_id, string source_guild_id)
    {
        if (string.IsNullOrWhiteSpace(recipient_id)) throw new ArgumentException("缺少接收用户 ID。", nameof(recipient_id));
        if (string.IsNullOrWhiteSpace(source_guild_id)) throw new ArgumentException("缺少来源频道 ID。", nameof(source_guild_id));
        this.recipient_id = recipient_id;
        this.source_guild_id = source_guild_id;
    }

    /// <summary>收件用户 ID。</summary>
    public string recipient_id { get; }

    /// <summary>双方共同的来源频道 ID。</summary>
    public string source_guild_id { get; }
}
