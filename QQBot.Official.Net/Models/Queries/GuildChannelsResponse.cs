using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildChannelsResponse : QueryResponse
{
    /// <summary>指定频道下的子频道列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("channels")] public IReadOnlyList<GuildChannelItem>? Channels { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Channels = null;

        try
        {
            if ((root as JsonArray ?? (root as JsonObject)?["channels"] as JsonArray) is { } array)
            {
                var items = new List<GuildChannelItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GuildChannelItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Channels = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Channels != null;
    }
}
