namespace QQBot.Official.Net.Models.Connection;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>返回的 Session 启动额度和并发限制。</summary>
public sealed class SessionStartLimit
{
    /// <summary>保存平台在同一次响应中报告的四个非负整数。</summary>
    /// <param name="total">每 24 小时可创建的 Session 数量。</param>
    /// <param name="remaining">查询时仍可创建的数量。</param>
    /// <param name="reset_after">额度重置前剩余毫秒数。</param>
    /// <param name="max_concurrency">每 5 秒可创建的 Session 数量。</param>
    internal SessionStartLimit(int total, int remaining, int reset_after, int max_concurrency)
    {
        this.total = total;
        this.remaining = remaining;
        this.reset_after = reset_after;
        this.max_concurrency = max_concurrency;
    }

    /// <summary>每 24 小时可创建的 Session 总数。</summary>
    public int total { get; }
    /// <summary>查询时还可以创建的 Session 数量。</summary>
    public int remaining { get; }
    /// <summary>距离配额重置的剩余毫秒数。</summary>
    public int reset_after { get; }
    /// <summary>每 5 秒可创建的 Session 数量，不是同时在线连接数。</summary>
    public int max_concurrency { get; }
}
