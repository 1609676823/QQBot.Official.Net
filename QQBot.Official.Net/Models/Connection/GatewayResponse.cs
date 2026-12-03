using System.Text.Json;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Connection;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">通用网关</see>及<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片网关</see>的响应；只读取所请求端点定义的字段。</summary>
internal sealed class GatewayResponse
{
    /// <summary>两个端点成功时都必填：本次连接应使用的 WSS 地址。</summary>
    [JsonPropertyName("url")]
    public string? url { get; }

    /// <summary>仅分片端点必填，平台建议的正整数片数。</summary>
    [JsonPropertyName("shards")]
    public int? shards { get; }

    /// <summary>仅分片端点必填，查询时平台报告的会话启动配额。</summary>
    [JsonPropertyName("session_start_limit")]
    public SessionStartLimitResponse? session_start_limit { get; }

    /// <summary>先检查平台错误，再读取地址；只有<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片网关查询</see>才映射片数和配额。</summary>
    /// <param name="json">网关发现响应的 JSON 根元素，只在本次构造中访问。</param>
    /// <param name="useShardedEndpoint">是否查询了带分片信息的端点。</param>
    /// <exception cref="BotGatewayException">根不是对象，或平台返回无效、非零的错误码。</exception>
    internal GatewayResponse(JsonElement json, bool useShardedEndpoint)
    {
        if (json.ValueKind != JsonValueKind.Object)
            throw new BotGatewayException("网关地址响应格式无效。");
        if (HttpErrorCodeAndExpiry.HasErrorCode(json, "code") || HttpErrorCodeAndExpiry.HasErrorCode(json, "err_code"))
            throw new BotGatewayException("平台拒绝了网关地址请求。");

        if (json.TryGetProperty(nameof(url), out var address) && address.ValueKind == JsonValueKind.String)
            url = address.GetString();
        if (!useShardedEndpoint) return;

        if (json.TryGetProperty(nameof(shards), out var shardCount) && shardCount.ValueKind == JsonValueKind.Number &&
            shardCount.TryGetInt32(out int count))
            shards = count;
        if (json.TryGetProperty(nameof(session_start_limit), out var limit) && limit.ValueKind == JsonValueKind.Object)
            session_start_limit = new SessionStartLimitResponse(limit);
    }

    /// <summary>校验平台返回的绝对 WSS 地址，不接受含用户凭据或片段的 URI，不发起握手。</summary>
    /// <returns>可以交给 WebSocket 连接器使用的地址。</returns>
    /// <exception cref="BotGatewayException">地址缺失或不符合 SDK 对 WSS 地址的要求。</exception>
    internal Uri GetEndpoint()
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
            !string.Equals(endpoint.Scheme, "wss", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(endpoint.Host) ||
            !string.IsNullOrEmpty(endpoint.UserInfo) || !string.IsNullOrEmpty(endpoint.Fragment))
            throw new BotGatewayException("网关未返回有效的 WSS 地址。");
        return endpoint;
    }

    /// <summary>地址通过校验后，检查分片专用字段并生成完整快照；不改变客户端的已发布快照。</summary>
    /// <returns>包含同一次查询的地址原文、建议片数及配额。剩余额度可以是零。</returns>
    /// <exception cref="BotGatewayException">建议片数不是正整数或配额字段缺失、类型错误、为负数。</exception>
    internal ShardedGatewayInfo ToShardedGatewayInfo()
    {
        if (shards is not > 0)
            throw new BotGatewayException("分片网关响应缺少有效的 shards。");
        if (session_start_limit is null)
            throw new BotGatewayException("分片网关响应缺少有效的 session_start_limit。");
        return new ShardedGatewayInfo(url!, shards.Value, session_start_limit.ToSessionStartLimit());
    }

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片响应</see>中嵌套的启动配额；四个字段在该对象中均为必填的非负整数。</summary>
    internal sealed class SessionStartLimitResponse
    {
        /// <summary>必填，每 24 小时允许创建的会话总数。</summary>
        [JsonPropertyName("total")]
        public int? total { get; }

        /// <summary>必填，查询时剩余的会话数，零表示额度用尽。</summary>
        [JsonPropertyName("remaining")]
        public int? remaining { get; }

        /// <summary>必填，距离额度重置的毫秒数。</summary>
        [JsonPropertyName("reset_after")]
        public int? reset_after { get; }

        /// <summary>必填，每 5 秒允许创建的会话数。</summary>
        [JsonPropertyName("max_concurrency")]
        public int? max_concurrency { get; }

        /// <summary>逐字段读取平台给出的配额；缺失、超出 Int32 或非 JSON 整数均不能当作零。</summary>
        /// <param name="json">分片响应中的 session_start_limit 对象。</param>
        internal SessionStartLimitResponse(JsonElement json)
        {
            if (json.TryGetProperty(nameof(total), out var totalField) && totalField.ValueKind == JsonValueKind.Number &&
                totalField.TryGetInt32(out int totalCount))
                total = totalCount;
            if (json.TryGetProperty(nameof(remaining), out var remainingField) && remainingField.ValueKind == JsonValueKind.Number &&
                remainingField.TryGetInt32(out int remainingCount))
                remaining = remainingCount;
            if (json.TryGetProperty(nameof(reset_after), out var resetField) && resetField.ValueKind == JsonValueKind.Number &&
                resetField.TryGetInt32(out int milliseconds))
                reset_after = milliseconds;
            if (json.TryGetProperty(nameof(max_concurrency), out var concurrencyField) && concurrencyField.ValueKind == JsonValueKind.Number &&
                concurrencyField.TryGetInt32(out int concurrentCount))
                max_concurrency = concurrentCount;
        }

        /// <summary>四项配额均通过检查后才生成公开的不可变结果。</summary>
        /// <returns>平台报告的同一份有效配额。</returns>
        /// <exception cref="BotGatewayException">任一字段缺失、无效或为负数。</exception>
        internal SessionStartLimit ToSessionStartLimit() => new(
            RequireCount(total, nameof(total)), RequireCount(remaining, nameof(remaining)),
            RequireCount(reset_after, nameof(reset_after)), RequireCount(max_concurrency, nameof(max_concurrency)));

        /// <summary>不把遗漏、错误类型或负数误当成合法的零额度。</summary>
        /// <param name="value">待校验的字段值。</param>
        /// <param name="name">源代码指定的官方字段名，不使用远端文本作为错误消息。</param>
        /// <returns>经过范围校验的非负整数。</returns>
        /// <exception cref="BotGatewayException">值为空或小于零。</exception>
        private static int RequireCount(int? value, string name) => value is >= 0
            ? value.Value : throw new BotGatewayException($"分片网关响应缺少有效的 {name}。");
    }
}
