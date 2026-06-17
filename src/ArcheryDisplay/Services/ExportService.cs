using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Models;
using MiniExcelLibs;

namespace ArcheryDisplay.Services;

public class ExportService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string ToCsv(RenderSession session)
    {
        var data = session.Data?.Data;
        if (data?.ColumnList is null) return "";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(string.Join(",", data.ColumnList.Select(EscapeCsv)));
        if (data.Rows is not null)
            foreach (var row in data.Rows)
                sb.AppendLine(string.Join(",", row.Select(v => EscapeCsv(v?.ToString() ?? ""))));
        return sb.ToString();
    }

    public string ToJson(RenderSession session)
    {
        var data = session.Data?.Data;
        if (data?.ColumnList is null) return "[]";

        // 导出处理后的格式: List<{col: value}>
        var rows = data.Rows?.Select(row =>
            data.ColumnList.Zip(row, (col, val) => (col, val))
                .ToDictionary(p => p.col, p => p.val)).ToList() ?? [];

        return JsonSerializer.Serialize(rows, JsonOpts);
    }

    public byte[] ToExcel(RenderSession session)
    {
        var data = session.Data?.Data;
        if (data?.ColumnList is null) return [];
        var rows = data.Rows?.Select(row =>
            data.ColumnList.Zip(row, (c, v) => (c, v))
                .ToDictionary(p => p.c, p => p.v)).ToList() ?? [];
        var stream = new MemoryStream();
        MiniExcel.SaveAs(stream, rows);
        return stream.ToArray();
    }

    /// <summary>
    /// CSV 字段转义（RFC 4180 兼容）
    /// 处理逗号、双引号、换行符(\n)、回车符(\r)
    /// 注意：\r\n 也会被正确处理，因为 \n 触发包裹，\r 在包裹内保留
    /// </summary>
    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        var needsQuoting = value.Contains(',')
            || value.Contains('"')
            || value.Contains('\n')
            || value.Contains('\r')
            || value.StartsWith(' ')
            || value.EndsWith(' ');

        return needsQuoting
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}