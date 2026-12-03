using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">流式回执中的消息引用</see>；不得在日志中输出原始内容。</summary>
public sealed class StreamMessageReference
{
    /// <summary>引用消息索引；缺失或错型时为 null。</summary>
    [JsonPropertyName("ref_idx")] public string? RefIdx { get; }

    /// <summary>从所属回执的同一棵节点树读取，不重新解析 JSON。</summary>
    /// <param name="node">嵌套对象节点。</param>
    internal StreamMessageReference(JsonObject node)
    {
        try
        {
            if (node["ref_idx"] is JsonValue field && field.TryGetValue<string>(out var value))
                RefIdx = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
    }
}
