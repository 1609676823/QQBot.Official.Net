using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/interactions_interaction_id.put.html">互动事件响应</see>。仅序列化要发送的官方字段。</summary>
internal sealed class InteractionAnswerRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="code">操作结果（0–5）。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    internal InteractionAnswerRequest(int code)
    {
        if (code is < 0 or > 5) throw new ArgumentOutOfRangeException(nameof(code));
        this.code = code;
    }

    /// <summary>操作结果（0–5）。</summary>
    public int code { get; }
}
