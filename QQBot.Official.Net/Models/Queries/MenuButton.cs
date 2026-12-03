using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套数据（MenuButton），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuButton
{
    /// <summary>按钮名称，最多 10 个字符，一个中文汉字算2个字符。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>按钮类型，可选值：switch（开关）、send_message（发送消息）、link（链接跳转）、menu（含子菜单的折叠项）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("type")] public string? Type { get; private set; }

    /// <summary>子菜单列表，仅 type=menu 时有效。子菜单最多 5 个，不支持再嵌套子菜单。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("sub_menu_items")] public IReadOnlyList<MenuChildButton>? SubMenuItems { get; private set; }

    /// <summary>发送的内容，仅 type=send_message 时有效。用户点击后该文本会自动填入聊天输入框。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("send_message")] public string? SendMessage { get; private set; }

    /// <summary>跳转链接 URL，仅 type=link 时有效。用户点击后跳转到该地址，链接必须以https://开头。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("link")] public string? Link { get; private set; }

    /// <summary>开关配置，仅 type=switch 时有效。定义开关的标识和默认状态。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("switch")] public MenuSwitch? Switch { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuButton。</returns>
    internal static MenuButton FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuButton();
        try
        {
            if (fields["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["type"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Type = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["sub_menu_items"] is JsonArray array)
            {
                var items = new List<MenuChildButton>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(MenuChildButton.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.SubMenuItems = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["send_message"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.SendMessage = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["link"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Link = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["switch"] is JsonObject child)
                item.Switch = MenuSwitch.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
