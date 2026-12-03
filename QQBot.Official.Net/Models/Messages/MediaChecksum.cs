namespace QQBot.Official.Net.Models.Messages;

/// <summary>验证 QQ 素材和富媒体上传使用的十六进制摘要；不读取或上传本地文件。</summary>
internal static class MediaChecksum
{
    /// <summary>拒绝缺失、长度不符或含非十六进制字符的文件校验值。</summary>
    /// <param name="value">调用方按协议计算的 MD5 或 SHA1。</param>
    /// <param name="length">期望的十六进制字符数。</param>
    /// <param name="name">参数名；异常不包含原值。</param>
    /// <exception cref="ArgumentException">摘要格式无效。</exception>
    internal static void RequireHex(string value, int length, string name)
    {
        if (value is null || value.Length != length || value.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("校验摘要的长度或格式无效。", name);
    }
}
