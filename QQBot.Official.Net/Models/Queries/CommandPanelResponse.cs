using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.get.html">查询指令面板详情</see>的响应。完整正文由基类保留。</summary>
public sealed class CommandPanelResponse : QueryResponse
{
    /// <summary>面板 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("panel_id")] public string? PanelId { get; private set; }

    /// <summary>生效场景，可选值：c2c（单聊）、group（群聊）、channel（文字子频道）、dm（频道私信）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("scope")] public string? Scope { get; private set; }

    /// <summary>作用范围，可选值：all（全局配置）、specific（指定用户/群生效）。仅 c2c/group 场景可能为 specific。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("target_type")] public string? TargetType { get; private set; }

    /// <summary>面板配置内容。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("panel")] public MenuPanel? Panel { get; private set; }

    /// <summary>面板创建时间，RFC3339 格式（如 2024-01-15T10:30:00Z）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("created_at")] public string? CreatedAt { get; private set; }

    /// <summary>面板更新时间，RFC3339 格式（如 2024-01-15T10:30:00Z）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("updated_at")] public string? UpdatedAt { get; private set; }

    /// <summary>面板版本号。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("version")] public long? Version { get; private set; }

    /// <summary>关联的用户 openid 列表。仅 c2c 场景且 target_type=specific 时返回，最多 1000 条。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("user_openids")] public IReadOnlyList<string>? UserOpenIds { get; private set; }

    /// <summary>关联的群 openid 列表。仅 group 场景且 target_type=specific 时返回，最多 1000 条。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("group_openids")] public IReadOnlyList<string>? GroupOpenIds { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        PanelId = null;
        Scope = null;
        TargetType = null;
        Panel = null;
        CreatedAt = null;
        UpdatedAt = null;
        Version = null;
        UserOpenIds = null;
        GroupOpenIds = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["panel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                PanelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["scope"] is JsonValue field && field.TryGetValue<string>(out var value))
                Scope = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["target_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                TargetType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["panel"] is JsonObject child)
                Panel = MenuPanel.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["created_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                CreatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["updated_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                UpdatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["version"] is JsonValue field && field.TryGetValue<long>(out var value))
                Version = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["user_openids"] is JsonArray array)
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
                UserOpenIds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["group_openids"] is JsonArray array)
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
                GroupOpenIds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(PanelId);
    }
}
