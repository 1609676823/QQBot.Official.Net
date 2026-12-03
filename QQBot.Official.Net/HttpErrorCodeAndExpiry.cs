using System.Globalization;
using System.Text.Json;

namespace QQBot.Official.Net;

/// <summary>错误码与令牌有效秒数共用的整数兼容规则；分片和配额字段不接受整数字符串。</summary>
internal static class HttpErrorCodeAndExpiry
{
    /// <summary>按 SDK 的兼容规则读取错误码或令牌有效秒数：允许整数以及十进制整数字符串。</summary>
    /// <param name="field">未作转换的 JSON 字段。</param>
    /// <returns>Int64 值；字段不是受支持的整数表示时返回 null。</returns>
    internal static long? ReadInteger(JsonElement field)
    {
        if (field.ValueKind == JsonValueKind.Number && field.TryGetInt64(out long number)) return number;
        if (field.ValueKind == JsonValueKind.String &&
            long.TryParse(field.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            return parsed;
        return null;
    }

    /// <summary>错误码可以省略；一旦出现就必须是能解释的零值，null 和错误类型也表示失败。</summary>
    /// <param name="json">需检查业务错误码的响应对象。</param>
    /// <param name="name">本接口使用的错误码字段名。</param>
    /// <returns>指定错误码存在但无效或非零时为 true。</returns>
    internal static bool HasErrorCode(JsonElement json, string name) =>
        json.TryGetProperty(name, out var code) && ReadInteger(code) != 0;
}
