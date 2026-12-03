using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套数据（MenuPanelItem），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuPanelItem
{
    /// <summary>元素名称。type=command 时用户点击后该内容会填入聊天输入框；type=link 时仅用于面板展示 最多 14 个字符，约 7 个中文汉字。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>元素描述，用于补充说明该指令或链接的功能，在面板中展示给用户 最多 30 个字符，约 15 个中文汉字。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("desc")] public string? Desc { get; private set; }

    /// <summary>元素类型，可选值：command（指令）、link（链接跳转）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("type")] public string? Type { get; private set; }

    /// <summary>是否仅管理员可操作。true 时仅频道/群管理员可点击，false 时所有用户可点击。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("only_admin")] public bool? OnlyAdmin { get; private set; }

    /// <summary>跳转链接 URL，仅 type=link 时有效。用户点击后在浏览器中打开该地址。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("link")] public string? Link { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuPanelItem。</returns>
    internal static MenuPanelItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuPanelItem();
        try
        {
            if (fields["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["desc"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Desc = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields["only_admin"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.OnlyAdmin = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["link"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Link = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
