namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messagereference">频道引用</see>可选择引用失败后是否继续发送。</summary>
public sealed class ChannelMessageReference : OutboundReference
{
    /// <summary>是否忽略取得被引用消息时的错误；未指定时不发送此字段。</summary>
    public bool? ignore_get_message_error { get; set; }
}
