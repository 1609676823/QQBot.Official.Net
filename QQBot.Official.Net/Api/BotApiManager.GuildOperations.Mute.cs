using System.Globalization;
using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute.html">设置频道全员禁言</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="mute_end_timestamp">禁言到期 Unix 秒的数字字符串；0 解除，优先于时长。</param>
    /// <param name="mute_seconds">禁言时长的秒数字符串；0 解除。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task SetGuildMuteAsync(string guild_id, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildMutePeriod(mute_end_timestamp, mute_seconds);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/mute";
        return SendNoContentOperationAsync(new HttpMethod("PATCH"), endpoint,
            new GuildMuteRequest { mute_end_timestamp = mute_end_timestamp, mute_seconds = mute_seconds }, token, "设置频道全员禁言", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute.html">设置频道全员禁言</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="SetGuildMuteAsync"/>
    public void SetGuildMute(string guild_id, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null) =>
        SetGuildMuteAsync(guild_id, mute_end_timestamp, mute_seconds, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_member_mute.html">设置频道成员禁言</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="user_id">频道成员的用户 ID。</param>
    /// <param name="mute_end_timestamp">禁言到期 Unix 秒的数字字符串；0 解除，优先于时长。</param>
    /// <param name="mute_seconds">禁言时长的秒数字符串；0 解除。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task SetGuildMemberMuteAsync(string guild_id, string user_id, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildMutePeriod(mute_end_timestamp, mute_seconds);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/members/{PathSegment(user_id, nameof(user_id))}/mute";
        return SendNoContentOperationAsync(new HttpMethod("PATCH"), endpoint,
            new GuildMuteRequest { mute_end_timestamp = mute_end_timestamp, mute_seconds = mute_seconds }, token, "设置频道成员禁言", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_member_mute.html">设置频道成员禁言</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="SetGuildMemberMuteAsync"/>
    public void SetGuildMemberMute(string guild_id, string user_id, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null) =>
        SetGuildMemberMuteAsync(guild_id, user_id, mute_end_timestamp, mute_seconds, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html">批量设置频道成员禁言</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="user_ids">批量设置的目标成员列表；返回值仅包含实际设置成功者。</param>
    /// <param name="mute_end_timestamp">禁言到期 Unix 秒的数字字符串；0 解除，优先于时长。</param>
    /// <param name="mute_seconds">禁言时长的秒数字符串；0 解除。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<GuildMuteMembersResponse> SetGuildMembersMuteAsync(string guild_id, string[] user_ids, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (user_ids is null || user_ids.Length == 0 || user_ids.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("至少指定一个有效的成员 ID。", nameof(user_ids));
        CheckGuildMutePeriod(mute_end_timestamp, mute_seconds);
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/mute";
        return SendOperationAsync<GuildMuteMembersResponse>(new HttpMethod("PATCH"), endpoint,
            new GuildBatchMuteRequest { mute_end_timestamp = mute_end_timestamp, mute_seconds = mute_seconds, user_ids = user_ids }, token, "批量设置频道成员禁言", HttpStatusCode.OK);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html">批量设置频道成员禁言</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="SetGuildMembersMuteAsync"/>
    public GuildMuteMembersResponse SetGuildMembersMute(string guild_id, string[] user_ids, string? mute_end_timestamp = null, string? mute_seconds = null, string? token = null) =>
        SetGuildMembersMuteAsync(guild_id, user_ids, mute_end_timestamp, mute_seconds, token).GetAwaiter().GetResult();

    /// <summary>本地校验频道禁言两个可选的秒数字符串，传零保留解除禁言的含义。</summary>
    /// <param name="mute_end_timestamp">优先适用的 Unix 秒。</param>
    /// <param name="mute_seconds">相对秒数。</param>
    private static void CheckGuildMutePeriod(string? mute_end_timestamp, string? mute_seconds)
    {
        if (mute_end_timestamp is null && mute_seconds is null) throw new ArgumentException("须指定到期时间或禁言时长。", nameof(mute_seconds));
        if (mute_end_timestamp is not null && !ulong.TryParse(mute_end_timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("到期时间必须为秒数字符串。", nameof(mute_end_timestamp));
        if (mute_seconds is not null && !ulong.TryParse(mute_seconds, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("时长必须为秒数字符串。", nameof(mute_seconds));
    }
}
