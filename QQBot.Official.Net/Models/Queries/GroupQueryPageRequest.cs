using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary>群申请、审批策略及黑名单查询共用的分页正文；只写调用方提供的参数。</summary>
/// <param name="cursor">上页的不透明游标；首次可不传。</param>
/// <param name="limit">此次请求的页大小；各接口分别校验上限。</param>
internal sealed class GroupQueryPageRequest(string? cursor, int? limit)
{
    /// <summary>上一页返回的 next_cursor。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? cursor { get; } = cursor;

    /// <summary>页大小；省略时由平台决定。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? limit { get; } = limit;
}
