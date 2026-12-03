using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Messages;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    private static readonly JsonSerializerOptions OperationJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>在业务参数通过校验后，为当前客户端发送一次操作并验证具名 JSON 回执。</summary>
    /// <typeparam name="T">逐字段解析并校验此端点的响应模型。</typeparam>
    /// <param name="method">官方方法。</param>
    /// <param name="path">固定主机下、路径段已经编码的相对地址。</param>
    /// <param name="body">请求 DTO、专用 multipart 正文或 null；不会发送空占位 JSON。</param>
    /// <param name="token">本次调用的原始凭证，省略时换取一次。</param>
    /// <param name="operation">固定中文操作名，不含用户输入。</param>
    /// <param name="expectedStatus">官方明确规定唯一成功 HTTP 状态时指定。</param>
    /// <returns>回执已校验时完成。没有公开取消参数，不重试或重连，传输资源由 SDK 释放。</returns>
    private Task<T> SendOperationAsync<T>(HttpMethod method, string path, object? body, string? token, string operation,
        HttpStatusCode? expectedStatus = null)
        where T : OperationResponse, new() =>
        ExecuteOperationAsync<T>(method, path, body, token, operation, false, expectedStatus);

    /// <summary>发送无业务数据的操作；拒绝失败状态、非零业务码、畸形或意外的业务正文。</summary>
    /// <param name="method">官方方法。</param>
    /// <param name="path">已编码的相对路径。</param>
    /// <param name="body">可选请求模型。</param>
    /// <param name="token">本次凭证，可省略。</param>
    /// <param name="operation">固定操作名。</param>
    /// <param name="expectedStatus">仅当官网限定唯一成功 HTTP 状态时填写。</param>
    /// <returns>收到成功确认时完成；SDK 释放 HTTP 资源。</returns>
    private Task SendNoContentOperationAsync(HttpMethod method, string path, object? body, string? token,
        string operation, HttpStatusCode? expectedStatus = null) =>
        ExecuteOperationAsync<OperationAcknowledgement>(method, path, body, token, operation, true, expectedStatus);

    /// <summary>共享一次 HTTP 请求的生命周期；空回包仅适用于明确无内容的操作。</summary>
    /// <typeparam name="T">对应接口的结果类型。</typeparam>
    /// <param name="method">HTTP 方法。</param>
    /// <param name="path">固定 API 主机内的路径。</param>
    /// <param name="body">本次序列化模型或 multipart 内容。</param>
    /// <param name="token">显式令牌或 null。</param>
    /// <param name="operation">用于脱敏异常的固定操作名。</param>
    /// <param name="allowEmpty">是否允许空正文。</param>
    /// <param name="expectedStatus">必须匹配的状态，或 null。</param>
    /// <returns>任务在响应完成解析校验后返回，不自动重复有副作用的操作。</returns>
    private async Task<T> ExecuteOperationAsync<T>(HttpMethod method, string path, object? body, string? token,
        string operation, bool allowEmpty, HttpStatusCode? expectedStatus) where T : OperationResponse, new()
    {
        owner.ThrowIfDisposed();
        using var request = new HttpRequestMessage(method, "https://api.bot.qq.com" + path);
        if (body is HttpContent multipart) request.Content = multipart;
        else if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), OperationJson), Encoding.UTF8, "application/json");
        if (string.IsNullOrWhiteSpace(token)) token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        try
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("QQBot", token);
            using var response = await httpClient.SendAsync(request).ConfigureAwait(false);
            bool ok = response.IsSuccessStatusCode && (!expectedStatus.HasValue || expectedStatus == response.StatusCode);
            // 频道发送可能将待审核放在非成功 HTTP 中；此分支仍须同时验证审核码和非空审核 ID。
            bool possibleAudit = typeof(T) == typeof(MessageSendResponse) && response.StatusCode == HttpStatusCode.BadRequest;
            if (!ok && !possibleAudit)
                throw new BotApiException($"{operation}失败（HTTP {(int)response.StatusCode}）。");
            if (response.Content is null)
            {
                if (ok && allowEmpty) return new T();
                throw new BotApiException($"{operation}缺少响应正文。");
            }
            using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            var json = await reader.ReadToEndAsync().ConfigureAwait(false);
            var result = new T();
            if (ok && allowEmpty && json.Length == 0) return result;
            result.realJsonstring = json;
            if (!result.IsSuccess || (!ok && result is not MessageSendResponse { IsPendingAudit: true }))
                throw new BotApiException($"{operation}回执未通过校验。");
            return result;
        }
        catch (BotApiException) { throw; }
        catch (Exception) { throw new BotApiException($"无法完成{operation}或读取回执。"); }
    }
}
