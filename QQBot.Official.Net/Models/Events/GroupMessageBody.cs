using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群全量消息体</see>，逐字段读取。</summary>
public sealed class GroupMessageBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageBody(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["author"] is JsonObject field) Author = new GroupMessageAuthor(field);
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
            if (node["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["message_scene"] is JsonObject field) MessageScene = new GroupMessageScene(field);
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
            if (node["mentions"] is JsonArray items)
            {
                var result = new List<GroupMessageMention>();
                foreach (var item in items)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new GroupMessageMention(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Mentions = result.AsReadOnly();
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
        try
        {
            if (node["union_group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionGroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>对象 ID，不取网关顶层事件 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>消息发送者；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("author")] public GroupMessageAuthor? Author { get; }

    /// <summary>原样的消息正文；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; }

    /// <summary>群 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; }

    /// <summary>消息发送时间（RFC3339）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; }

    /// <summary>消息内容类型；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("message_type")] public long? MessageType { get; }

    /// <summary>消息发生场景；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("message_scene")] public GroupMessageScene? MessageScene { get; }

    /// <summary>本条消息的附件；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("attachments")] public IReadOnlyList<GroupMessageAttachment>? Attachments { get; }

    /// <summary>本条消息中被提及的成员；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("mentions")] public IReadOnlyList<GroupMessageMention>? Mentions { get; }

    /// <summary>结构化卡片；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("ark_data")] public GroupMessageArk? ArkData { get; }

    /// <summary>子消息元素；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("msg_elements")] public IReadOnlyList<GroupMessageElement>? MsgElements { get; }

    /// <summary>绑定第三方应用时的跨应用群 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("union_group_openid")] public string? UnionGroupOpenId { get; }
}
