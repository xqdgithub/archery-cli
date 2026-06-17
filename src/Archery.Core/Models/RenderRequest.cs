namespace Archery.Core.Models;

public class RenderRequest
{
    public string? SessionId { get; set; }
    public string? Title { get; set; }
    /// <summary>查询结果数据（必填，默认为空实例）</summary>
    public QueryResponse Data { get; set; } = new();
    public QueryContext? Context { get; set; }
    public Dictionary<string, string>? CustomInfo { get; set; }
}
