using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.post.html">群黑名单操作</see>的回执，并非列表中所有成员都已操作成功。</summary>
public sealed class GroupBlacklistUpdatedResponse : OperationResponse
{
    /// <summary>服务端未能加入或移出的成员；空列表表示没有报告失败，不会重试。</summary>
    [JsonPropertyName("fail_openids")] public IReadOnlyList<string>? FailOpenIds { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        FailOpenIds = null;
        try
        {
            if ((root as JsonObject)?["fail_openids"] is not JsonArray array) return false;
            var failed = new List<string>();
            foreach (var item in array)
            {
                try
                {
                    if (item is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                        failed.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                }
                catch (Exception ex) when (IsFieldError(ex)) { }
            }
            FailOpenIds = failed;
            // 损坏的失败清单不能被解释为“所有人成功”。
            return failed.Count == array.Count;
        }
        catch (Exception ex) when (IsFieldError(ex)) { return false; }
    }
}
