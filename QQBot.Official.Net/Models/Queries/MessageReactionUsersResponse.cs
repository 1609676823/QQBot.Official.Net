using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>的响应。完整正文由基类保留。</summary>
public sealed class MessageReactionUsersResponse : QueryResponse
{
    /// <summary>本页使用指定表情进行表态的用户，包含用户标识、名称和头像。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("users")] public IReadOnlyList<ReactionUser>? Users { get; private set; }

    /// <summary>平台为下一页返回的不透明游标；若未结束，将它原样用作下次请求的 cookie。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("cookie")] public string? Cookie { get; private set; }

    /// <summary>是否已返回最后一页；true 表示无需继续拉取。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("is_end")] public bool? IsEnd { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Users = null;
        Cookie = null;
        IsEnd = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["users"] is JsonArray array)
            {
                var items = new List<ReactionUser>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(ReactionUser.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Users = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["cookie"] is JsonValue field && field.TryGetValue<string>(out var value))
                Cookie = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["is_end"] is JsonValue field && field.TryGetValue<bool>(out var value))
                IsEnd = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Users is not null;
    }
}
