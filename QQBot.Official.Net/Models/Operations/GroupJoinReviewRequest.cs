using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>入群申请审批指令；仅用于发送官方字段。</summary>
public sealed class GroupJoinReviewRequest
{
    /// <summary>approve 或 decline。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>待处理申请的 ID。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? join_request_id { get; set; }

    /// <summary>拒绝此次入群申请的理由。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? reject_reason { get; set; }

    /// <summary>拒绝时是否同时拉黑。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? add_to_member_blacklist { get; set; }
}
