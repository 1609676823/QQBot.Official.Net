namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html">QQ 单聊与群的普通被动文本回复请求</see>；不发送主动消息、卡片或附件。</summary>
internal sealed class QQTextReplyRequest
{
    /// <summary>用经过验证的原消息 ID 和新正文构造请求。</summary>
    /// <param name="msg_id">入站消息体的消息 ID。</param>
    /// <param name="content">未经修改的新文本。</param>
    /// <param name="msg_seq">调用方为这条回复选定的序号。</param>
    internal QQTextReplyRequest(string msg_id, string content, int msg_seq)
    {
        this.msg_id = msg_id;
        this.content = content;
        this.msg_seq = msg_seq;
    }

    /// <summary>普通文本内容，保留原始空白。</summary>
    public string content { get; }
    /// <summary>被动回复针对的消息 ID，不是事件 ID。</summary>
    public string msg_id { get; }
    /// <summary>QQ 单聊与群聊的普通文本类型固定为 0。</summary>
    public int msg_type => 0;
    /// <summary>与 msg_id 组合用于平台去重的序号。</summary>
    public int msg_seq { get; }
}
