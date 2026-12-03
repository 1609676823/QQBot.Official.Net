using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/message_setting.html">获取频道消息频率的设置详情</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildMessageSettingResponse : QueryResponse
{
    /// <summary>平台下发的创建私信限制标记 disable_create_dm，按响应的布尔值返回，不取反。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("disable_create_dm")] public bool? DisableCreateDm { get; private set; }

    /// <summary>平台下发的主动推送限制标记 disable_push_msg，按响应的布尔值返回，不取反。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("disable_push_msg")] public bool? DisablePushMsg { get; private set; }

    /// <summary>该频道消息频率设置列出的子频道 ID。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("channel_ids")] public IReadOnlyList<string>? ChannelIds { get; private set; }

    /// <summary>每个子频道允许的主动推送消息数上限，单位为条。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("channel_push_max_num")] public long? ChannelPushMaxNum { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        DisableCreateDm = null;
        DisablePushMsg = null;
        ChannelIds = null;
        ChannelPushMaxNum = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["disable_create_dm"] is JsonValue field && field.TryGetValue<bool>(out var value))
                DisableCreateDm = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
            else if (fields?["disable_create_dm"] is JsonValue text && text.TryGetValue<string>(out var flag) && bool.TryParse(flag, out value))
                DisableCreateDm = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["disable_push_msg"] is JsonValue field && field.TryGetValue<bool>(out var value))
                DisablePushMsg = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
            else if (fields?["disable_push_msg"] is JsonValue text && text.TryGetValue<string>(out var flag) && bool.TryParse(flag, out value))
                DisablePushMsg = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["channel_ids"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                ChannelIds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["channel_push_max_num"] is JsonValue field && field.TryGetValue<long>(out var value))
                ChannelPushMaxNum = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return DisableCreateDm.HasValue || DisablePushMsg.HasValue || ChannelIds is not null || ChannelPushMaxNum.HasValue;
    }
}
