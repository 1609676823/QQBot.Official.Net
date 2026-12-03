using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/get_online_nums.html">获取子频道在线成员数</see>的响应。完整正文由基类保留。</summary>
public sealed class ChannelOnlineCountResponse : QueryResponse
{
    /// <summary>音视频或直播子频道的在线人数，单位为人；0 表示已报告无人在线，而非缺少数据。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("online_nums")] public long? OnlineNums { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        OnlineNums = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["online_nums"] is JsonValue field && field.TryGetValue<long>(out var value))
                OnlineNums = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return OnlineNums.HasValue && OnlineNums.Value >= 0;
    }
}
