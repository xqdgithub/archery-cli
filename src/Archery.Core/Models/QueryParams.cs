namespace Archery.Core.Models;

public class QueryParams
{
    public string InstanceName { get; set; } = "";
    public string DbName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string SqlContent { get; set; } = "";
    public int LimitNumber { get; set; } = 100;
}
