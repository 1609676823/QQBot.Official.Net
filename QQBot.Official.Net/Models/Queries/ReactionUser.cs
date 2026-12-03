using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>的嵌套数据（ReactionUser），与根响应共享一次 JSON 解析。</summary>
public sealed class ReactionUser
{
    /// <summary>做出本次表态的频道用户 ID，不是表情或消息的 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>表态用户的名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>表态用户的头像地址。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("avatar")] public string? Avatar { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 ReactionUser。</returns>
    internal static ReactionUser FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new ReactionUser();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["avatar"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Avatar = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
