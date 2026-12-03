using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的响应。完整正文由基类保留。</summary>
public sealed class GlobalMenuResponse : QueryResponse
{
    /// <summary>当前菜单的版本号。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("version")] public long? Version { get; private set; }

    /// <summary>当前生效的菜单配置。未设置过菜单时该字段为空。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("menu")] public MenuConfiguration? Menu { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Version = null;
        Menu = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["version"] is JsonValue field && field.TryGetValue<long>(out var value))
                Version = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["menu"] is JsonObject child)
                Menu = MenuConfiguration.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        // 官方允许“尚未设置菜单”；显式的 null 与缺少全部成功字段或错型不同。
        return Version.HasValue || Menu != null ||
            (fields is not null && fields.TryGetPropertyValue("menu", out var menu) && menu is null);
    }
}
