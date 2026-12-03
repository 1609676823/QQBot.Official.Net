namespace QQBot.Official.Net;

/// <summary>一个网关订阅类别。多个类别通过按位或合并，不代表应用已经获得相应权限。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
public sealed class Intent
{
    /// <summary>频道和子频道变更事件（第 0 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent GUILDS = new(0);
    /// <summary>频道成员变更事件（第 1 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent GUILD_MEMBERS = new(1);
    /// <summary>私域频道消息事件（第 9 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent GUILD_MESSAGES = new(9);
    /// <summary>频道消息表态变更事件（第 10 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent GUILD_MESSAGE_REACTIONS = new(10);
    /// <summary>频道私信事件（第 12 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent DIRECT_MESSAGE = new(12);
    /// <summary>群成员变更与入群申请（第 24 位），例如<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">入群申请</see>。选择此位不等于已获平台权限。</summary>
    public static readonly Intent GROUP_MEMBER_EVENT = new(24);
    /// <summary>群聊和单聊事件（第 25 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent GROUP_AND_C2C_EVENT = new(25);
    /// <summary>互动操作事件（第 26 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent INTERACTION = new(26);
    /// <summary>消息审核结果事件（第 27 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent MESSAGE_AUDIT = new(27);
    /// <summary>私域论坛事件（第 28 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent FORUMS_EVENT = new(28);
    /// <summary>音频动作事件（第 29 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent AUDIO_ACTION = new(29);
    /// <summary>公域频道消息事件（第 30 位）；见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</summary>
    public static readonly Intent PUBLIC_GUILD_MESSAGES = new(30);

    /// <summary>从左移位数和左操作数构造类别；拒绝非法位号和超出 32 位的结果。</summary>
    /// <param name="bitIndex">从最低有效位起计数的左移位数，取值 0–31。</param>
    /// <param name="baseValue">左移之前的无符号整数；官方现有命名类别使用默认值 1。</param>
    /// <exception cref="ArgumentOutOfRangeException">位号超出范围，或左移时会丢失有效位。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
    public Intent(int bitIndex, uint baseValue = 1u)
    {
        if (bitIndex < 0 || bitIndex > 31) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (baseValue > (uint.MaxValue >> bitIndex)) throw new ArgumentOutOfRangeException(nameof(baseValue));
        BitIndex = bitIndex;
        BaseValue = baseValue;
    }

    /// <summary>构造时指定的左移位数，从零开始。</summary>
    public int BitIndex { get; }
    /// <summary>构造时指定的左操作数，尚未移动到目标位。</summary>
    public uint BaseValue { get; }
    /// <summary>本类别对应的 32 位掩码；与其他类别按位或得到 Identify 的 <c>d.intents</c>。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限与位号</see>。</remarks>
    public uint Mask => BaseValue << BitIndex;
}
