using System.Net.Http;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.put.html">修改全局自定义菜单</see>；本次操作只提交一次。</summary>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<BotConfigurationVersionResponse> UpdateGlobalMenuAsync(BotMenuRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/menu";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.menu?.items is { } items)
        {
            if (items.Length > 10) throw new ArgumentOutOfRangeException(nameof(request), "菜单最多十项。");
            foreach (var item in items)
            {
                if (item is null || item.type is not (null or "menu" or "link" or "switch" or "send_message"))
                    throw new ArgumentException("菜单类型无效。", nameof(request));
                ValidateMenuLink(item.link);
                if (item.sub_menu_items is not { } children) continue;
                if (item.type != "menu" || children.Length > 5) throw new ArgumentException("子菜单只能用于 menu，最多五项。", nameof(request));
                foreach (var child in children)
                {
                    if (child is null || child.type is not (null or "send_message" or "link")) throw new ArgumentException("子菜单类型无效。", nameof(request));
                    ValidateMenuLink(child.link);
                }
            }
        }
        return SendOperationAsync<BotConfigurationVersionResponse>(HttpMethod.Put, path, request, token, "修改全局自定义菜单");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.put.html">修改全局自定义菜单</see>。</summary>
    /// <inheritdoc cref="UpdateGlobalMenuAsync"/>
    public BotConfigurationVersionResponse UpdateGlobalMenu(BotMenuRequest request, string? token = null) =>
        UpdateGlobalMenuAsync(request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.post.html">创建指令面板</see>；本次操作只提交一次。</summary>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<CreatedPanelResponse> CreateCommandPanelAsync(CreatePanelRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/panels";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.scope is not ("c2c" or "group" or "dm" or "channel") ||
            request.target_type is not (null or "all" or "specific") ||
            (request.target_type == "specific" && request.scope is not ("c2c" or "group")) ||
            (request.user_openids != null && (request.scope != "c2c" || request.target_type != "specific")) ||
            (request.group_openids != null && (request.scope != "group" || request.target_type != "specific")))
            throw new ArgumentException("面板场景和关联范围不匹配。", nameof(request));
        if (request.user_openids != null) ValidateOperationIds(request.user_openids, 20, nameof(request.user_openids));
        if (request.group_openids != null) ValidateOperationIds(request.group_openids, 20, nameof(request.group_openids));
        ValidateCommandPanel(request.panel);
        return SendOperationAsync<CreatedPanelResponse>(HttpMethod.Post, path, request, token, "创建指令面板");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.post.html">创建指令面板</see>。</summary>
    /// <inheritdoc cref="CreateCommandPanelAsync"/>
    public CreatedPanelResponse CreateCommandPanel(CreatePanelRequest request, string? token = null) =>
        CreateCommandPanelAsync(request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id_target.put.html">修改指令面板关联对象</see>；本次操作只提交一次。</summary>
    /// <param name="panel_id">要操作的指令面板 ID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>服务端确认无业务结果时完成。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task UpdateCommandPanelTargetsAsync(string panel_id, PanelTargetsRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/panels/{PathSegment(panel_id, nameof(panel_id))}/target";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.op is not ("add" or "del") || (request.user_openids is null) == (request.group_openids is null))
            throw new ArgumentException("请选择一种关联对象，并指定 add 或 del。", nameof(request));
        ValidateOperationIds(request.user_openids ?? request.group_openids, 20, nameof(request));
        return SendNoContentOperationAsync(HttpMethod.Put, path, request, token, "修改指令面板关联对象");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id_target.put.html">修改指令面板关联对象</see>。</summary>
    /// <inheritdoc cref="UpdateCommandPanelTargetsAsync"/>
    public void UpdateCommandPanelTargets(string panel_id, PanelTargetsRequest request, string? token = null) =>
        UpdateCommandPanelTargetsAsync(panel_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.put.html">修改指令面板</see>；本次操作只提交一次。</summary>
    /// <param name="panel_id">要操作的指令面板 ID。</param>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<BotConfigurationVersionResponse> UpdateCommandPanelAsync(string panel_id, UpdatePanelRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/panels/{PathSegment(panel_id, nameof(panel_id))}";
        if (request is null) throw new ArgumentNullException(nameof(request));
        ValidateCommandPanel(request.panel);
        return SendOperationAsync<BotConfigurationVersionResponse>(HttpMethod.Put, path, request, token, "修改指令面板");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.put.html">修改指令面板</see>。</summary>
    /// <inheritdoc cref="UpdateCommandPanelAsync"/>
    public BotConfigurationVersionResponse UpdateCommandPanel(string panel_id, UpdatePanelRequest request, string? token = null) =>
        UpdateCommandPanelAsync(panel_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.delete.html">删除指令面板</see>；本次操作只提交一次。</summary>
    /// <param name="panel_id">要操作的指令面板 ID。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>服务端确认无业务结果时完成。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task DeleteCommandPanelAsync(string panel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/v2/panels/{PathSegment(panel_id, nameof(panel_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, path, null, token, "删除指令面板");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.delete.html">删除指令面板</see>。</summary>
    /// <inheritdoc cref="DeleteCommandPanelAsync"/>
    public void DeleteCommandPanel(string panel_id, string? token = null) =>
        DeleteCommandPanelAsync(panel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_generate_url_link.post.html">生成分享链接</see>；本次操作只提交一次。</summary>
    /// <param name="request">将按官方键名提交的业务参数。</param>
    /// <param name="token">原始访问令牌；空白时为本次操作单独换取。</param>
    /// <returns>通过状态与业务字段校验的回执。没有公开取消参数，不需要释放回执。</returns>
    /// <exception cref="ArgumentException">参数无效，不发起业务请求。</exception>
    /// <exception cref="BotAuthenticationException">获取访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或回执不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已释放。</exception>
    public Task<BotShareLinkResponse> GenerateBotShareLinkAsync(BotShareLinkRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = "/v2/generate_url_link";
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.callback_data?.Length > 32) throw new ArgumentOutOfRangeException(nameof(request), "回传数据最多 32 个字符。");
        return SendOperationAsync<BotShareLinkResponse>(HttpMethod.Post, path, request, token, "生成分享链接");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_generate_url_link.post.html">生成分享链接</see>。</summary>
    /// <inheritdoc cref="GenerateBotShareLinkAsync"/>
    public BotShareLinkResponse GenerateBotShareLink(BotShareLinkRequest request, string? token = null) =>
        GenerateBotShareLinkAsync(request, token).GetAwaiter().GetResult();

    /// <summary>在联网前检查菜单或指令面板中的非空链接。</summary>
    /// <param name="link">可选的 HTTPS 跳转地址。</param>
    private static void ValidateMenuLink(string? link)
    {
        if (link != null && (!Uri.TryCreate(link, UriKind.Absolute, out var target) || target.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("菜单链接必须为 HTTPS 地址。", nameof(link));
    }

    /// <summary>创建及更新均用同一套面板结构限制。</summary>
    /// <param name="panel">覆盖原有内容的完整面板配置。</param>
    private static void ValidateCommandPanel(BotPanelDefinition panel)
    {
        if (panel is null) throw new ArgumentNullException(nameof(panel));
        if (panel.remark?.Length > 255 || panel.items?.Length > 20)
            throw new ArgumentOutOfRangeException(nameof(panel), "面板最多二十项，备注最多 255 个字符。");
        if (panel.items is null) return;
        foreach (var item in panel.items)
        {
            if (item is null || item.type is not (null or "command" or "link"))
                throw new ArgumentException("面板元素类型无效。", nameof(panel));
            ValidateMenuLink(item.link);
        }
    }

    /// <summary>检查各端点自己的批量限制，不自动拆分、丢弃或补全标识。</summary>
    /// <param name="ids">显式提交的对象标识。</param>
    /// <param name="limit">该接口允许的最大条数。</param>
    /// <param name="name">调用参数名。</param>
    private static void ValidateOperationIds(string[]? ids, int limit, string name)
    {
        if (ids is null || ids.Length == 0 || ids.Length > limit || ids.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("标识列表为空、含空标识或超出单次操作限制。", name);
    }
}
