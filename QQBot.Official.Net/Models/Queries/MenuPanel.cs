using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套数据（MenuPanel），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuPanel
{
    /// <summary>面板元素列表，定义面板中展示的指令或链接项，一个指令面板里最多配置 20 个面板元素。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("items")] public IReadOnlyList<MenuPanelItem>? Items { get; private set; }

    /// <summary>面板备注，用于开发者标记面板用途，最多 255 个字符，不对用户展示。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("remark")] public string? Remark { get; private set; }

    /// <summary>面板版本号。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("version")] public long? Version { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuPanel。</returns>
    internal static MenuPanel FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuPanel();
        try
        {
            if (fields["items"] is JsonArray array)
            {
                var items = new List<MenuPanelItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(MenuPanelItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.Items = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["remark"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Remark = Convert.ToString(value, CultureInfo.InvariantCulture);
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
