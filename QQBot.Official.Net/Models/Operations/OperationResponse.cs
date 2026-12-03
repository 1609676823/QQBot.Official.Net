using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>QQ HTTP 业务操作返回的原文、平台状态与解析生命周期；派生类校验本端点的回执。</summary>
public abstract class OperationResponse
{
    private string? originalText;

    /// <summary>完整 HTTP 正文，包含空白、转义和未知字段。重新赋值会清空上次结果，原文不参与序列化或日志。</summary>
    [JsonIgnore]
    public string? realJsonstring
    {
        get => originalText;
        set => DeserializeRequest(value);
    }

    /// <summary>本次响应符合对应端点的成功形状，且没有平台错误。</summary>
    internal bool IsSuccess { get; private set; }

    /// <summary>保留原文并只建一次节点树。坏字段单独隔离，显式无效或非零错误码不会被当作成功。</summary>
    /// <param name="json">未经修改的完整响应，可为 null。</param>
    public void DeserializeRequest(string? json)
    {
        originalText = json;
        IsSuccess = false;
        JsonNode? root = null;
        bool accepted = false;
        try
        {
            if (!string.IsNullOrWhiteSpace(json)) root = JsonNode.Parse(json!);
            accepted = root is JsonObject or JsonArray;
            if (root is JsonObject obj)
            {
                _ = obj.Count; // 强制展开，拒绝根对象中的重复键。
                foreach (string name in new[] { "code", "err_code" })
                {
                    if (!obj.TryGetPropertyValue(name, out var node)) continue;
                    if (node is not JsonValue field || !field.TryGetValue<JsonElement>(out var v) ||
                        HttpErrorCodeAndExpiry.ReadInteger(v) is not long code || !AcceptsCode(name, code) ||
                        (v.ValueKind == JsonValueKind.String && v.GetString()!.IndexOf('\0') >= 0))
                        accepted = false;
                }
            }
        }
        catch (Exception ex) when (IsFieldError(ex)) { accepted = false; root = null; }

        // 即使输入无效也运行映射，确保所有字段和集合均对应最后一次输入。
        IsSuccess = ReadFields(root) && accepted;
    }

    /// <summary>普通操作只允许零错误码；具备待审核回执的发送操作可识别明确的审核状态。</summary>
    /// <param name="field">错误码字段名。</param>
    /// <param name="code">验证过的整数值。</param>
    /// <returns>该状态是否可交给端点继续校验。</returns>
    internal virtual bool AcceptsCode(string field, long code) => code == 0;

    /// <summary>从同一棵树重置并映射本端点的数据，报告成功所需字段是否存在。</summary>
    /// <param name="root">当前 JSON 根，输入无效时为 null。</param>
    /// <returns>形状及本端点必需字段是否有效。</returns>
    internal abstract bool ReadFields(JsonNode? root);

    /// <summary>仅隔离 JSON 类型、格式或数值转换问题，不吞掉传输异常。</summary>
    /// <param name="error">字段映射期间捕获的异常。</param>
    /// <returns>该异常是否只应影响当前字段。</returns>
    internal static bool IsFieldError(Exception error) =>
        error is JsonException or InvalidOperationException or ArgumentException or FormatException or OverflowException;
}
