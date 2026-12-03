using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Connection;

namespace QQBot.Official.Net.Models.Events;

/// <summary>本次托管连接首次确认的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY 鉴权成功通知</see>，含完整网关信封与会话数据。</summary>
/// <remarks>事件与观察者共享同一实例。请勿在回调中重新赋值原文，也不要记录其中的会话标识或用户信息。</remarks>
public sealed class ReadyEventArgs : EventArgs
{
    private string? originalText;

    /// <summary>创建空的 READY 模型；给 <see cref="realJsonstring"/> 赋值可独立解析，不改变任何连接状态。</summary>
    public ReadyEventArgs() { }

    /// <summary>从接收循环重组的原文及已解析的节点读取同一份<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY 信封</see>，不再解析 JSON 文本。</summary>
    /// <param name="text">重组后未经改动的完整下行文本。</param>
    /// <param name="payload">从该文本解析的网关信封。</param>
    internal ReadyEventArgs(string text, JsonObject payload)
    {
        originalText = text;
        ReadEnvelope(payload);
    }

    /// <summary>接收到的完整原文，不参与序列化。赋值时清除旧字段并解析本次输入。</summary>
    [JsonIgnore]
    public string? realJsonstring
    {
        get => originalText;
        set => DeserializeRequest(value);
    }

    /// <summary>网关操作码；READY 派发使用整数 0，缺失或错型时为 null。</summary>
    [JsonPropertyName("op")] public long? Op { get; private set; }

    /// <summary>网关事件名；确认时应为大写 READY，缺失或错型时为 null。</summary>
    [JsonPropertyName("t")] public string? T { get; private set; }

    /// <summary>该报文携带的可选网关序号；缺失或不是有效整数时为 null。</summary>
    [JsonPropertyName("s")] public long? S { get; private set; }

    /// <summary>顶层可选事件 ID；不是会话标识，缺失、错型或空白时为 null。</summary>
    [JsonPropertyName("id")] public string? EventId { get; private set; }

    /// <summary>READY 的会话数据；操作码、事件名或事件体类型不匹配时为 null。</summary>
    [JsonPropertyName("d")] public ReadyData? Data { get; private set; }

    /// <summary>本次会话的不透明标识，取 d.session_id；不是非空白 JSON 字符串时为 null。</summary>
    [JsonIgnore] public string? SessionId => Data?.SessionId;

    /// <summary>保存并解析一份新的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY 信封</see>；不会确认会话、发送心跳或发布通知。</summary>
    /// <param name="json">完整报文。即使输入为 null、空白或无效 JSON，也将清除旧字段并保留这次输入。</param>
    public void DeserializeRequest(string? json)
    {
        originalText = json;
        Op = S = null;
        T = EventId = null;
        Data = null;
        if (string.IsNullOrWhiteSpace(json)) return;

        JsonNode? envelope;
        try { envelope = JsonNode.Parse(json!); }
        catch (JsonException) { return; }
        catch (ArgumentException) { return; }
        if (envelope is JsonObject payload) ReadEnvelope(payload);
    }

    /// <summary>逐项读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>；只将 READY 的 d 解释为会话数据。</summary>
    /// <param name="payload">当前原文解析出的对象。</param>
    private void ReadEnvelope(JsonObject payload)
    {
        try
        {
            if (payload["op"] is JsonValue field && field.TryGetValue<long>(out var value))
                Op = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (ReadyData.IsInvalidField(error)) { }
        try
        {
            if (payload["t"] is JsonValue field && field.TryGetValue<string>(out var value))
                T = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (ReadyData.IsInvalidField(error)) { }
        try
        {
            if (payload["s"] is JsonValue field && field.TryGetValue<long>(out var value))
                S = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (ReadyData.IsInvalidField(error)) { }
        try
        {
            if (payload["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                EventId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (ReadyData.IsInvalidField(error)) { }

        if (Op != 0 || T != "READY") return;
        try
        {
            if (payload["d"] is JsonObject data) Data = new ReadyData(data);
        }
        catch (Exception error) when (ReadyData.IsInvalidField(error)) { }
    }
}
