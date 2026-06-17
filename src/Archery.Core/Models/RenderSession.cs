namespace Archery.Core.Models;

public class RenderSession
{
    public string SessionId { get; set; } = Guid.NewGuid().ToString();
    /// <summary>会话标题（默认使用时间戳生成）</summary>
    public string Title { get; set; } = "";
    public QueryResponse? Data { get; set; }
    public QueryContext? Context { get; set; }
    public Dictionary<string, string>? CustomInfo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<Dictionary<string, object?>> GetRowDictionaries()
    {
        var queryData = Data?.Data;
        if (queryData?.ColumnList is null || queryData?.Rows is null)
            return [];

        return queryData.Rows.Select(row =>
            queryData.ColumnList
                .Select((col, i) => new KeyValuePair<string, object?>(col, i < row.Count ? row[i] : null))
                .ToDictionary(kv => kv.Key, kv => kv.Value))
            .ToList();
    }
}
