using System.Globalization;
using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Operations;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">创建频道公告</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="request">按官方字段填写本次操作的请求。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<GuildAnnouncementResponse> CreateGuildAnnouncementAsync(string guild_id, GuildAnnouncementRequest request, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.announces_type > 1) throw new ArgumentOutOfRangeException(nameof(request.announces_type));
        if (!string.IsNullOrWhiteSpace(request.message_id))
        {
            if (string.IsNullOrWhiteSpace(request.channel_id) || request.announces_type == 1)
                throw new ArgumentException("消息公告须指定子频道且类型为成员公告。", nameof(request));
        }
        else if (request.recommend_channels is null || request.recommend_channels.Length is < 1 or > 3 ||
            request.recommend_channels.Any(c => c is null || string.IsNullOrWhiteSpace(c.channel_id)))
            throw new ArgumentException("推荐公告须包含一至三个有效的子频道。", nameof(request));
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/announces";
        return SendOperationAsync<GuildAnnouncementResponse>(HttpMethod.Post, endpoint,
            request, token, "创建频道公告");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">创建频道公告</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="CreateGuildAnnouncementAsync"/>
    public GuildAnnouncementResponse CreateGuildAnnouncement(string guild_id, GuildAnnouncementRequest request, string? token = null) =>
        CreateGuildAnnouncementAsync(guild_id, request, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/delete_guild_announces.html">删除频道公告</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="guild_id">频道 ID。</param>
    /// <param name="message_id">消息 ID；当删除操作支持全部时可按官方约定传 all。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task DeleteGuildAnnouncementAsync(string guild_id, string message_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/guilds/{PathSegment(guild_id, nameof(guild_id))}/announces/{PathSegment(message_id, nameof(message_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除频道公告", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/delete_guild_announces.html">删除频道公告</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="DeleteGuildAnnouncementAsync"/>
    public void DeleteGuildAnnouncement(string guild_id, string message_id, string? token = null) =>
        DeleteGuildAnnouncementAsync(guild_id, message_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/put_pins_message.html">添加子频道精华消息</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">消息 ID；当删除操作支持全部时可按官方约定传 all。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<PinnedMessagesResponse> PinChannelMessageAsync(string channel_id, string message_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/pins/{PathSegment(message_id, nameof(message_id))}";
        return SendOperationAsync<PinnedMessagesResponse>(HttpMethod.Put, endpoint,
            null, token, "添加子频道精华消息");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/put_pins_message.html">添加子频道精华消息</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="PinChannelMessageAsync"/>
    public PinnedMessagesResponse PinChannelMessage(string channel_id, string message_id, string? token = null) =>
        PinChannelMessageAsync(channel_id, message_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/delete_pins_message.html">删除子频道精华消息</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">消息 ID；当删除操作支持全部时可按官方约定传 all。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task UnpinChannelMessageAsync(string channel_id, string message_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/pins/{PathSegment(message_id, nameof(message_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除子频道精华消息", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/delete_pins_message.html">删除子频道精华消息</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="UnpinChannelMessageAsync"/>
    public void UnpinChannelMessage(string channel_id, string message_id, string? token = null) =>
        UnpinChannelMessageAsync(channel_id, message_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html">创建日程</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="schedule">日程可写属性，起止时间使用毫秒数字字符串。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ScheduleResponse> CreateScheduleAsync(string channel_id, GuildScheduleInput schedule, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildSchedule(schedule);
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/schedules";
        return SendOperationAsync<ScheduleResponse>(HttpMethod.Post, endpoint,
            new GuildScheduleRequest { schedule = schedule }, token, "创建日程");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html">创建日程</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="CreateScheduleAsync"/>
    public ScheduleResponse CreateSchedule(string channel_id, GuildScheduleInput schedule, string? token = null) =>
        CreateScheduleAsync(channel_id, schedule, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/patch_schedule.html">修改日程</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="schedule_id">日程 ID。</param>
    /// <param name="schedule">日程可写属性，起止时间使用毫秒数字字符串。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ScheduleResponse> UpdateScheduleAsync(string channel_id, string schedule_id, GuildScheduleInput schedule, string? token = null)
    {
        owner.ThrowIfDisposed();
        CheckGuildSchedule(schedule);
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/schedules/{PathSegment(schedule_id, nameof(schedule_id))}";
        return SendOperationAsync<ScheduleResponse>(new HttpMethod("PATCH"), endpoint,
            new GuildScheduleRequest { schedule = schedule }, token, "修改日程");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/patch_schedule.html">修改日程</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="UpdateScheduleAsync"/>
    public ScheduleResponse UpdateSchedule(string channel_id, string schedule_id, GuildScheduleInput schedule, string? token = null) =>
        UpdateScheduleAsync(channel_id, schedule_id, schedule, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/delete_schedule.html">删除日程</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="schedule_id">日程 ID。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task DeleteScheduleAsync(string channel_id, string schedule_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/schedules/{PathSegment(schedule_id, nameof(schedule_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除日程", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/delete_schedule.html">删除日程</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="DeleteScheduleAsync"/>
    public void DeleteSchedule(string channel_id, string schedule_id, string? token = null) =>
        DeleteScheduleAsync(channel_id, schedule_id, token).GetAwaiter().GetResult();

    /// <summary>日程时间使用毫秒数字字符串，提醒级别沿用官方字符串取值。</summary>
    /// <param name="schedule">本次写入的日程字段。</param>
    private static void CheckGuildSchedule(GuildScheduleInput schedule)
    {
        if (schedule is null) throw new ArgumentNullException(nameof(schedule));
        if (schedule.name is null && schedule.description is null && schedule.start_timestamp is null && schedule.end_timestamp is null && schedule.jump_channel_id is null && schedule.remind_type is null)
            throw new ArgumentException("至少填写一个日程字段。", nameof(schedule));
        if (schedule.start_timestamp is not null && !ulong.TryParse(schedule.start_timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("开始时间必须是毫秒数字字符串。", nameof(schedule.start_timestamp));
        if (schedule.end_timestamp is not null && !ulong.TryParse(schedule.end_timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out _)) throw new ArgumentException("结束时间必须是毫秒数字字符串。", nameof(schedule.end_timestamp));
        if (schedule.remind_type is not (null or "0" or "1" or "2" or "3" or "4" or "5")) throw new ArgumentOutOfRangeException(nameof(schedule.remind_type));
    }
}
