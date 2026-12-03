using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>对显式选取的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>保留完整原文；独立于连接状态、事件注册和发送接口。</summary>
public abstract class ReceivedGatewayEnvelope
{
    private string? originalText;

    /// <summary>仅 SDK 的具体消息/表态视图能构造此信封。</summary>
    private protected ReceivedGatewayEnvelope() { }

    /// <summary>整条收到的文本，可能含鉴权信息、签名地址和用户信息。只在显式读取时提供，不参与序列化；重新赋值将替换上次所有字段。</summary>
    [JsonIgnore] public string? realJsonstring { get => originalText; set => DeserializeRequest(value); }

    /// <summary>操作码；只解释整数 0 的派发事件。</summary>
    [JsonPropertyName("op")] public long? Op { get; private set; }
    /// <summary>平台事件名；区分大小写。</summary>
    [JsonPropertyName("t")] public string? T { get; private set; }
    /// <summary>网关下行序号，不是元素排列顺序。</summary>
    [JsonPropertyName("s")] public long? S { get; private set; }
    /// <summary>顶层事件 ID，不是消息 ID。</summary>
    [JsonPropertyName("id")] public string? EventId { get; private set; }

    /// <summary>显式解析一个完整信封；不改动网关会话，不下载附件，不分发新事件。</summary>
    /// <param name="json">完整文本，错误输入仅清除旧字段并保留本次原文。</param>
    public void DeserializeRequest(string? json)
    {
        originalText = json;
        Op = S = null;
        T = EventId = null;
        ReadBody(null, null);
        if (string.IsNullOrWhiteSpace(json)) return;
        JsonObject root;
        try
        {
            if (JsonNode.Parse(json!) is not JsonObject obj) return;
            _ = obj.Count; // 拒绝根级重复键的歧义。
            root = obj;
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { return; }
        try
        {
            if (root["op"] is JsonValue field && field.TryGetValue<long>(out var v)) Op = Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (root["t"] is JsonValue field && field.TryGetValue<string>(out var v)) T = Convert.ToString(v, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (root["s"] is JsonValue field && field.TryGetValue<long>(out var v)) S = Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (root["id"] is JsonValue field && field.TryGetValue<string>(out var v)) EventId = Convert.ToString(v, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        if (Op != 0 || T is null) return;
        try
        {
            if (root["d"] is not JsonObject body) return;
            _ = body.Count;
            ReadBody(T, body);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>只解释本类型的事件；null 表示重置所有业务字段。</summary>
    /// <param name="eventType">准确的事件名称。</param>
    /// <param name="body">事件体；在同一棵树上读取。</param>
    internal abstract void ReadBody(string? eventType, JsonObject? body);
}
