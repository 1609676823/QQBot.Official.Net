using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>的响应。完整正文由基类保留。</summary>
public sealed class BotGuildsResponse : QueryResponse
{
    /// <summary>本页中机器人已加入的频道，按平台给出的顺序返回。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("guilds")] public IReadOnlyList<BotGuildSummary>? Guilds { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Guilds = null;

        try
        {
            if ((root as JsonArray ?? (root as JsonObject)?["guilds"] as JsonArray) is { } array)
            {
                var items = new List<BotGuildSummary>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(BotGuildSummary.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Guilds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Guilds != null;
    }
}
