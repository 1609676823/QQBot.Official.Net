namespace QQBot.Official.Net.Models.Connection;

/// <summary>一次<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>查询返回的不可变快照，不表示已建立分片连接。</summary>
public sealed class ShardedGatewayInfo
{
    /// <summary>保存同一次分片发现中经过校验的地址、片数和配额。</summary>
    /// <param name="url">平台返回的绝对 WSS 地址。</param>
    /// <param name="shards">平台建议的分片数。</param>
    /// <param name="session_start_limit">查询时的 Session 启动限制。</param>
    internal ShardedGatewayInfo(string url, int shards, SessionStartLimit session_start_limit)
    {
        this.url = url;
        this.shards = shards;
        this.session_start_limit = session_start_limit;
    }

    /// <summary>本次查询获得的 WSS 地址原文；可能含查询参数，请勿输出到日志。</summary>
    public string url { get; }
    /// <summary>平台建议的分片数；仅供参考，不会据此自动打开多条连接。</summary>
    public int shards { get; }
    /// <summary>这次发现返回的 Session 启动限制，不是实时计数。</summary>
    public SessionStartLimit session_start_limit { get; }
}
