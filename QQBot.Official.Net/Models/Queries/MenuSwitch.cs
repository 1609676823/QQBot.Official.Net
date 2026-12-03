using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套数据（MenuSwitch），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuSwitch
{
    /// <summary>开关标识，用户切换时下发的消息扩展字段中会包含该标识。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("switch_id")] public string? SwitchId { get; private set; }

    /// <summary>开关的默认状态：true 为开启，false 为关闭。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("default")] public bool? Default { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuSwitch。</returns>
    internal static MenuSwitch FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuSwitch();
        try
        {
            if (fields["switch_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.SwitchId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["default"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Default = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
