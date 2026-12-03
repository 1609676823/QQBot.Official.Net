using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群消息场景</see>，逐字段读取。</summary>
public sealed class GroupMessageScene
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageScene(JsonObject node)
    {
        try
        {
            if (node["source"] is JsonValue field && field.TryGetValue<string>(out var value))
                Source = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["ext"] is JsonArray items)
            {
                var result = new List<string>();
                foreach (var item in items)
                {
                    try
                    {
                        // 这里只投影文档定义的两种引用索引，不把鉴权值和未知扩展传播到可序列化的 DTO。
                        if (item is JsonValue field && field.TryGetValue<string>(out var value) && value is not null &&
                            (value.StartsWith("msg_idx=", StringComparison.Ordinal) ||
                             value.StartsWith("ref_msg_idx=", StringComparison.Ordinal)))
                            result.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Ext = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>场景来源；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("source")] public string? Source { get; }

    /// <summary>可识别的消息索引和引用索引；不投影鉴权或未知扩展，字段缺失或错型时为 null。</summary>
    [JsonPropertyName("ext")] public IReadOnlyList<string>? Ext { get; }
}
