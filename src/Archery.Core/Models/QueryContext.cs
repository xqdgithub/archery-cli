namespace Archery.Core.Models;

public class QueryContext
{
    public string InstanceName { get; set; } = "";
    public string DbName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string SqlContent { get; set; } = "";
    public int LimitNumber { get; set; } = 100;
    public DateTime QueryTimestamp { get; set; } = DateTime.Now;
    public string Source { get; set; } = "CLI";
}
