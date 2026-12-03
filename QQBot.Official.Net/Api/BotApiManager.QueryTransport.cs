using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary>在固定 QQ API 主机发送一次查询，不重试、不缓存，正文只进入本端点的接收类。</summary>
    /// <typeparam name="T">负责本接口协议映射与成功判断的具名响应。</typeparam>
    /// <param name="path">已处理路径段及查询串的 SDK 端点。</param>
    /// <param name="token">本次查询使用的原始令牌。</param>
    /// <param name="operation">固定的功能名称，仅用于脱敏错误信息。</param>
    /// <param name="jsonBody">仅文档声明分页 JSON 正文的接口传入；一般 GET 不带正文。</param>
    /// <returns>HTTP、业务错误码及端点必需字段均校验成功后的响应。</returns>
    private async Task<T> SendQueryAsync<T>(string path, string token, string operation, string? jsonBody = null)
        where T : QueryResponse, new()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.bot.qq.com" + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("QQBot", token);
            if (jsonBody is not null)
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new BotApiException($"{operation}失败（HTTP {(int)response.StatusCode}）。");

            using var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var reader = new StreamReader(body, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            var result = new T { realJsonstring = await reader.ReadToEndAsync().ConfigureAwait(false) };
            if (!result.IsSuccess) throw new BotApiException($"{operation}响应未通过校验。");
            return result;
        }
        catch (BotApiException) { throw; }
        catch (Exception) { throw new BotApiException($"无法完成{operation}或读取响应。"); }
    }

    /// <summary>验证必需标识并编码成 URI 的单个路径段，不允许点段被当作路径跳转。</summary>
    /// <param name="value">调用方传入的标识。</param>
    /// <param name="name">业务参数名，用于本地参数异常。</param>
    /// <returns>编码后的一个 URI 路径段。</returns>
    private static string PathSegment(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or "..")
            throw new ArgumentException("必须提供有效的资源标识。", name);
        return Uri.EscapeDataString(value);
    }

    /// <summary>将非 null 参数按不变文化编码进查询串；不改动游标或替平台填默认值。</summary>
    /// <param name="path">已经处理过路径段的相对端点。</param>
    /// <param name="parameters">协议字段名及原值；null 表示省略。</param>
    /// <returns>可直接发送的路径和查询串。</returns>
    private static string WithQuery(string path, params (string Name, object? Value)[] parameters)
    {
        var parts = new List<string>();
        foreach (var (name, value) in parameters)
        {
            if (value is null) continue;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture)!;
            parts.Add(name + "=" + Uri.EscapeDataString(text));
        }
        return parts.Count == 0 ? path : path + "?" + string.Join("&", parts);
    }
}
