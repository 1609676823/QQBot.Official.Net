using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套数据（MenuConfiguration），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuConfiguration
{
    /// <summary>菜单项列表，最多 10 个，按列表顺序从左到右展示。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("items")] public IReadOnlyList<MenuButton>? Items { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuConfiguration。</returns>
    internal static MenuConfiguration FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuConfiguration();
        try
        {
            if (fields["items"] is JsonArray array)
            {
                var items = new List<MenuButton>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(MenuButton.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.Items = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
