using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套数据（MenuPanelRecord），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuPanelRecord
{
    /// <summary>面板 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("panel_id")] public string? PanelId { get; private set; }

    /// <summary>这条面板记录生效的场景：c2c、group、channel 或 dm。缺失或类型不符时为 null。</summary>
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

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuPanelRecord。</returns>
    internal static MenuPanelRecord FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuPanelRecord();
        try
        {
            if (fields["panel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.PanelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["scope"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Scope = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["target_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.TargetType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["panel"] is JsonObject child)
                item.Panel = MenuPanel.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["created_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.CreatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["updated_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UpdatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["version"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Version = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
