namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">文字子频道及频道私信的普通被动文本回复请求</see>；不发送主动消息、卡片或附件。</summary>
internal sealed class ChannelTextReplyRequest
{
    /// <summary>用经过验证的原消息 ID 和新正文构造请求。</summary>
    /// <param name="msg_id">入站消息体的消息 ID。</param>
    /// <param name="content">未经修改的新文本。</param>
    internal ChannelTextReplyRequest(string msg_id, string content)
    {
        this.msg_id = msg_id;
        this.content = content;
    }

    /// <summary>普通文本内容，保留原始空白。</summary>
    public string content { get; }
    /// <summary>被动回复针对的消息 ID，不是事件 ID。</summary>
    public string msg_id { get; }
}
