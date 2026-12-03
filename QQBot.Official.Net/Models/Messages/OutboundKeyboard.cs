using System.Globalization;
using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>模板按钮或自定义键盘。</summary>
public sealed class OutboundKeyboard
{
    /// <summary>已注册的键盘模板标识，与 content 二选一。</summary>
    public string? id { get; set; }
    /// <summary>自定义布局：rows 中列出按钮行及按钮的 render_data、action 等字段。</summary>
    public JsonObject? content { get; set; }

    /// <summary>可发送 Markdown 键盘的目的地；频道私信不在其中。</summary>
    internal enum Destination
    {
        /// <summary>QQ 单聊。</summary>
        User,
        /// <summary>QQ 群。</summary>
        Group,
        /// <summary>文字子频道。</summary>
        Channel
    }

    /// <summary>检查<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/msg-btn.html">消息按钮</see>的模板或自定义布局；同一键盘至多五行，每行至多五个按钮。</summary>
    /// <param name="destination">决定可用按钮样式、权限类型和指令行为的目的地。</param>
    /// <exception cref="ArgumentException">不是一种有效的键盘形状，或同一键盘内出现重复按钮 ID。</exception>
    internal void Validate(Destination destination)
    {
        if ((id == null) == (content == null)) throw new ArgumentException("键盘模板和自定义布局二选一。");
        if (id != null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("键盘模板 ID 不能为空白。");
            return;
        }
        if (content!["rows"] is not JsonArray { Count: >= 1 and <= 5 } rows)
            throw new ArgumentException("键盘需要一到五个非空按钮行。");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (row is not JsonObject fields || fields["buttons"] is not JsonArray { Count: >= 1 and <= 5 } items)
                throw new ArgumentException("每行应包含一到五个按钮。");
            foreach (var item in items)
            {
                if (item is not JsonObject button || button.Count == 0) throw new ArgumentException("键盘按钮必须是非空对象。");
                if (button.ContainsKey("id") && (button["id"] is not JsonValue identifier || !identifier.TryGetValue<string>(out var text) ||
                    string.IsNullOrWhiteSpace(text) || !ids.Add(text))) throw new ArgumentException("同一键盘中填写的按钮 ID 必须非空且唯一。");
                ValidateButton(button, destination);
            }
        }
    }

    /// <summary>检查单个按钮的展示、动作及权限。QQ 发送详情允许样式 3、4；文字子频道遵守按钮专题的 0、1。</summary>
    /// <param name="button">调用方实际要提交的按钮对象。</param><param name="destination">当前发送目的地。</param>
    private static void ValidateButton(JsonObject button, Destination destination)
    {
        if (button["render_data"] is not JsonObject render || button["action"] is not JsonObject action ||
            action["permission"] is not JsonObject permission)
            throw new ArgumentException("按钮缺少 render_data、action 或 action.permission 对象。");

        string label = RequiredText(render, "label");
        if (destination != Destination.Channel && new StringInfo(label).LengthInTextElements > 10)
            throw new ArgumentException("QQ 按钮的 label 最多十个字符。");
        RequiredText(render, "visited_label");
        int style = RequiredInteger(render, "style");
        if (style is not (0 or 1) && !(destination != Destination.Channel && style is 3 or 4))
            throw new ArgumentException("当前会话不支持此按钮样式。");

        int type = RequiredInteger(action, "type");
        if (type is < 0 or > 2) throw new ArgumentException("按钮操作类型必须为 0、1 或 2。");
        RequiredText(action, "data");
        RequiredText(action, "unsupport_tips");
        int permissionType = RequiredInteger(permission, "type");
        if (permissionType is < 0 or > 3 || (permissionType == 3 || permission.ContainsKey("specify_role_ids")) && destination != Destination.Channel)
            throw new ArgumentException("权限类型无效；指定身份组仅适用于文字子频道。");
        foreach (var name in new[] { "specify_user_ids", "specify_role_ids" })
        {
            if (permission.ContainsKey(name) && (permission[name] is not JsonArray ids || ids.Any(item =>
                item is not JsonValue identifier || !identifier.TryGetValue<string>(out var id) || string.IsNullOrWhiteSpace(id))))
                throw new ArgumentException("指定用户或身份组须使用字符串标识列表。");
        }
        if (action.ContainsKey("anchor") && (destination != Destination.User || type != 2 || RequiredInteger(action, "anchor") != 1))
            throw new ArgumentException("仅 QQ 单聊的指令按钮可设置 anchor=1 唤起选图器。");
    }

    /// <summary>检查出站按键协议的必填文本，不把缺字段、空白或错误类型当作默认值。</summary>
    /// <param name="fields">当前出站子对象。</param><param name="name">必填键名。</param><returns>不为空白的原字符串。</returns>
    private static string RequiredText(JsonObject fields, string name) =>
        fields[name] is JsonValue value && value.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text)
            ? text! : throw new ArgumentException("按钮缺少有效的字符串字段：" + name);

    /// <summary>仅接受 JSON 整数，不能传用引号包裹的数值或由浮点数取整。</summary>
    /// <param name="fields">当前出站子对象。</param><param name="name">必填键名。</param><returns>可由 Int32 表示的协议整数。</returns>
    private static int RequiredInteger(JsonObject fields, string name) =>
        fields[name] is JsonValue value && int.TryParse(value.ToJsonString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number : throw new ArgumentException("按钮缺少有效的整数字段：" + name);
}
