using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html">QQ 单聊</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">群聊</see>发出文本后的回执，可能包含扩展引用信息。</summary>
public sealed class QQTextReplyResponse : TextReplyResponse
{
    /// <summary>可选的消息引用扩展信息，未返回对象时为 null。</summary>
    [JsonPropertyName("ext_info")] public MessageExtInfo? ExtInfo { get; private set; }

    /// <summary>平台返回的扩展字段；此对象只从所属回执读取，不单独接收原文。</summary>
    public sealed class MessageExtInfo
    {
        /// <summary>新消息的可选引用索引，不是消息 ID；缺失或错型时为 null。</summary>
        [JsonPropertyName("ref_idx")] public string? RefIdx { get; internal set; }
    }

    /// <inheritdoc/>
    internal override void ReadReplyFields(JsonObject? fields)
    {
        ExtInfo = null;
        try
        {
            if (fields?["ext_info"] is not JsonObject ext) return;
            _ = ext.Count;
            var info = new MessageExtInfo();
            try
            {
                if (ext?["ref_idx"] is JsonValue field && field.TryGetValue<string>(out var value))
                    info.RefIdx = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (IsInvalidField(ex)) { }
            ExtInfo = info;
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }
    }
}
