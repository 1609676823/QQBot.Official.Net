using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套数据（MenuChildButton），与根响应共享一次 JSON 解析。</summary>
public sealed class MenuChildButton
{
    /// <summary>二级菜单按钮的名称；最多 14 个字符（约 7 个汉字）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>二级按钮类型：send_message 或 link；二级项不再嵌套菜单。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("type")] public string? Type { get; private set; }

    /// <summary>类型为 send_message 时预填到聊天输入框的文本，不等于已发送消息。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("send_message")] public string? SendMessage { get; private set; }

    /// <summary>类型为 link 时的跳转 URL。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("link")] public string? Link { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 MenuChildButton。</returns>
    internal static MenuChildButton FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new MenuChildButton();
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

        return item;
    }
}
