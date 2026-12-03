using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">QQ 消息或频道消息的内容字段；不同字段之间没有原始片段顺序</see>。</summary>
public sealed class ReceivedMessageContent
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    /// <param name="channel">是否按频道 Message 协议读取。</param>
    /// <param name="group">是否按 QQ 群消息协议读取。</param>
    internal ReceivedMessageContent(JsonObject node, bool channel, bool group)
    {
        // 保存可检查的字段名，不把未知扩展的值或带 Parent 的 JsonNode 放到公开结果中。
        FieldNames = Array.AsReadOnly(node.Select(field => field.Key).ToArray());
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["author"] is JsonObject entry) Author = new ReceivedMessageUser(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((group) && node["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((group) && node["union_group_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                UnionGroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["edited_timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                EditedTimestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["seq"] is JsonValue field && field.TryGetValue<long>(out var value))
                Seq = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["seq_in_channel"] is JsonValue field && field.TryGetValue<string>(out var value))
                SeqInChannel = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((!channel) && node["message_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                MessageType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["attachments"] is JsonArray array)
            {
                var result = new List<GroupMessageAttachment>();
                foreach (var item in array)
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
            if ((group || channel) && node["mentions"] is JsonArray array)
            {
                var result = new List<ReceivedMessageUser>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedMessageUser(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Mentions = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["mention_everyone"] is JsonValue field && field.TryGetValue<bool>(out var value))
                MentionEveryone = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["embeds"] is JsonArray array)
            {
                var result = new List<ReceivedMessageEmbed>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedMessageEmbed(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Embeds = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["ark"] is JsonObject entry) Ark = new ReceivedChannelArk(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((channel) && node["message_reference"] is JsonObject entry) MessageReference = new ReceivedMessageReference(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((!channel) && node["message_scene"] is JsonObject entry) MessageScene = new GroupMessageScene(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((!channel) && node["ark_data"] is JsonObject entry) ArkData = new GroupMessageArk(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if ((!channel) && node["msg_elements"] is JsonArray array)
            {
                var result = new List<GroupMessageElement>();
                foreach (var item in array)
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

    /// <summary>事件体实际携带的键（含未知键）；完整值仍在接收模型原文，不把未知值输出到其他序列化。</summary>
    [JsonIgnore] public IReadOnlyList<string> FieldNames { get; }

    /// <summary>消息 ID，不取顶层事件 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>正文，保留平台的空白、表情或提及标记，不试图识别未声明的格式；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; }

    /// <summary>平台时间字符串；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; }

    /// <summary>发送者；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("author")] public ReceivedMessageUser? Author { get; }

    /// <summary>所在群的 OpenID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; }

    /// <summary>绑定应用时的群标识；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_group_openid")] public string? UnionGroupOpenId { get; }

    /// <summary>频道或频道私信会话 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; }

    /// <summary>子频道 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; }

    /// <summary>编辑时间（ISO8601）；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("edited_timestamp")] public string? EditedTimestamp { get; }

    /// <summary>旧版频道消息序号（不是内容片段位置）；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("seq")] public long? Seq { get; }

    /// <summary>同子频道的消息序号（不是内容片段位置）；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("seq_in_channel")] public string? SeqInChannel { get; }

    /// <summary>官方 QQ 消息类型数字，未知值保留；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("message_type")] public long? MessageType { get; }

    /// <summary>附件，顺序只在本数组内有效；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("attachments")] public IReadOnlyList<GroupMessageAttachment>? Attachments { get; }

    /// <summary>群或频道的提及对象；与附件之间没有跨字段位置；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("mentions")] public IReadOnlyList<ReceivedMessageUser>? Mentions { get; }

    /// <summary>频道内是否提及所有成员；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("mention_everyone")] public bool? MentionEveryone { get; }

    /// <summary>频道 Embed 列表，按平台数组顺序；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("embeds")] public IReadOnlyList<ReceivedMessageEmbed>? Embeds { get; }

    /// <summary>频道的模板 Ark；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("ark")] public ReceivedChannelArk? Ark { get; }

    /// <summary>频道的引用对象，独立于正文；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("message_reference")] public ReceivedMessageReference? MessageReference { get; }

    /// <summary>QQ 消息场景；只投影两类已知引用索引，绝不复制鉴权扩展；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("message_scene")] public GroupMessageScene? MessageScene { get; }

    /// <summary>QQ 结构化卡片（区别于频道 Ark），未知类型保留原名；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("ark_data")] public GroupMessageArk? ArkData { get; }

    /// <summary>递归 QQ 消息元素；可包含聊天记录或被引用内容，不等于可直接发送的顺序片段；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("msg_elements")] public IReadOnlyList<GroupMessageElement>? MsgElements { get; }
}
