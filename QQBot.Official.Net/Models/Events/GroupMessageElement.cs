using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">一项可包含引用或嵌套内容的群消息元素</see>，逐字段读取。</summary>
public sealed class GroupMessageElement
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageElement(JsonObject node)
    {
        try
        {
            if (node["msg_idx"] is JsonValue field && field.TryGetValue<string>(out var value))
                MsgIdx = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["message_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                MessageType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["content"] is JsonValue field && field.TryGetValue<string>(out var value))
                Content = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["attachments"] is JsonArray items)
            {
                var result = new List<GroupMessageAttachment>();
                foreach (var item in items)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new GroupMessageAttachment(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Attachments = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["ark_data"] is JsonObject field) ArkData = new GroupMessageArk(field);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["msg_elements"] is JsonArray items)
            {
                var result = new List<GroupMessageElement>();
                foreach (var item in items)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new GroupMessageElement(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                MsgElements = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>引用消息索引；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("msg_idx")] public string? MsgIdx { get; }

    /// <summary>消息内容类型；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("message_type")] public long? MessageType { get; }

    /// <summary>QQ 对本元素的类型标记；不认识的值归入 Unknown，原始数字仍可读取。</summary>
    [JsonIgnore] public ReceivedMessageKind Kind => ReceivedMessageChain.Classify(MessageType);

    /// <summary>原样的消息正文；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; }

    /// <summary>当前元素的附件；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("attachments")] public IReadOnlyList<GroupMessageAttachment>? Attachments { get; }

    /// <summary>当前元素的卡片；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("ark_data")] public GroupMessageArk? ArkData { get; }

    /// <summary>当前元素内的子元素；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("msg_elements")] public IReadOnlyList<GroupMessageElement>? MsgElements { get; }
}
