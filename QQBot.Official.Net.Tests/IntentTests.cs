using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>离线检查<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限</see>的类别位号和 SDK 的位移边界；不代表任何应用已获授权。</summary>
public class IntentTests
{
    /// <summary>逐项对照<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限">事件订阅权限</see>的命名类别与位号，并核对默认左操作数为 1。</summary>
    [Fact]
    public void OfficialCategoriesRetainTheirIndividualBitAndDefaultBase()
    {
        (Intent Item, int Bit)[] categories =
        [
            (Intent.GUILDS, 0), (Intent.GUILD_MEMBERS, 1), (Intent.GUILD_MESSAGES, 9),
            (Intent.GUILD_MESSAGE_REACTIONS, 10), (Intent.DIRECT_MESSAGE, 12),
            (Intent.GROUP_AND_C2C_EVENT, 25), (Intent.INTERACTION, 26), (Intent.MESSAGE_AUDIT, 27),
            (Intent.FORUMS_EVENT, 28), (Intent.AUDIO_ACTION, 29), (Intent.PUBLIC_GUILD_MESSAGES, 30)
        ];
        foreach (var (item, bit) in categories)
        {
            Assert.Equal(bit, item.BitIndex);
            Assert.Equal(1u, item.BaseValue);
            Assert.Equal(1u << bit, item.Mask);
            Assert.Equal(new Intent(bit, 1u).Mask, new Intent(bit).Mask);
        }
    }

    /// <summary>验证自定义左操作数和最高有效位，并确认越界位号或溢出不会静默截断。</summary>
    [Fact]
    public void ShiftUsesTheSuppliedBaseAndRejectsInvalidOrTruncatedResults()
    {
        var multi = new Intent(25, 3u);
        Assert.Equal(3u, multi.BaseValue);
        Assert.Equal(0x06000000u, multi.Mask);
        Assert.Equal(uint.MaxValue, new Intent(0, uint.MaxValue).Mask);
        Assert.Equal(0x80000000u, new Intent(31).Mask);
        Assert.ThrowsAny<ArgumentException>(() => new Intent(-1));
        Assert.ThrowsAny<ArgumentException>(() => new Intent(32));
        Assert.ThrowsAny<ArgumentException>(() => new Intent(31, 2u));
    }
}
