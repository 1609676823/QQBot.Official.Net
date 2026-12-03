using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messagearkobj">频道 Ark 的嵌套对象</see>。</summary>
public sealed class ReceivedArkObject
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedArkObject(JsonObject node)
    {
        try
        {
            if (node["obj_kv"] is JsonArray array)
            {
                var result = new List<ReceivedArkValue>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedArkValue(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                ObjKv = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>对象内的模板键值；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("obj_kv")] public IReadOnlyList<ReceivedArkValue>? ObjKv { get; }
}
