using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.patch.html">修改子频道，仅发送需要变更的属性</see>。仅用于发送，不持有响应原文。</summary>
public sealed class ChannelUpdateRequest
{
    /// <summary>子频道名。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>排序位置。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? position { get; set; }

    /// <summary>父分组 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? parent_id { get; set; }

    /// <summary>私密类型。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? private_type { get; set; }

    /// <summary>发言权限。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? speak_permission { get; set; }
}
