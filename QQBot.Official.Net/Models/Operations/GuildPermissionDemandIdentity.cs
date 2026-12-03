using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">回执中实际申请授权的接口</see>。</summary>
public sealed class GuildPermissionDemandIdentity
{
    /// <summary>HTTP 方法；缺失或错型时为 null。</summary>
    [JsonPropertyName("method")] public string? Method { get; }

    /// <summary>API 路径模板；缺失或错型时为 null。</summary>
    [JsonPropertyName("path")] public string? Path { get; }

    /// <summary>按各自类型读取当前的嵌套对象。坏字段不影响同级字段。</summary>
    /// <param name="fields">当前业务响应的子对象。</param>
    internal GuildPermissionDemandIdentity(JsonObject fields)
    {
        try
        {
            if (fields["method"] is JsonValue field && field.TryGetValue<string>(out var value))
                Method = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["path"] is JsonValue field && field.TryGetValue<string>(out var value))
                Path = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
    }
}
