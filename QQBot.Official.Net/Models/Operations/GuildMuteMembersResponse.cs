using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html">批量禁言的实际处理结果</see>。</summary>
public sealed class GuildMuteMembersResponse : OperationResponse
{
    /// <summary>已设置成功的成员 ID 列表，不代表输入列表的每一个都成功；缺失或错型时为 null。</summary>
    [JsonPropertyName("user_ids")] public IReadOnlyList<string>? UserIds { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        UserIds = null;
        if (root is not JsonObject fields) return false;
        try
        {
            if (fields["user_ids"] is JsonArray list)
            {
                var items = new List<string>();
                foreach (var item in list)
                {
                    try
                    {
                        if (item is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
                }
                UserIds = items.AsReadOnly();
            }
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        return UserIds is not null;
    }
}
