using System.Text.Json.Serialization;

namespace Archery.Core.Models;

public class QueryResponse
{
    public int Status { get; set; }
    public string Msg { get; set; } = "";
    public QueryData? Data { get; set; }
}

public class QueryData
{
    [JsonPropertyName("full_sql")]
    public string FullSql { get; set; } = "";

    [JsonPropertyName("is_execute")]
    public bool IsExecute { get; set; }

    [JsonPropertyName("checked")]
    public string? Checked { get; set; }

    [JsonPropertyName("is_masked")]
    public bool IsMasked { get; set; }

    [JsonPropertyName("query_time")]
    [JsonConverter(typeof(TolerantDoubleConverter))]
    public double QueryTime { get; set; }

    [JsonPropertyName("mask_rule_hit")]
    public bool MaskRuleHit { get; set; }

    [JsonPropertyName("mask_time")]
    [JsonConverter(typeof(TolerantDoubleConverter))]
    public double MaskTime { get; set; }

    public string? Warning { get; set; }
    public string? Error { get; set; }

    [JsonPropertyName("is_critical")]
    public bool IsCritical { get; set; }

    [JsonPropertyName("column_list")]
    public List<string> ColumnList { get; set; } = [];

    public List<List<object?>> Rows { get; set; } = [];

    [JsonPropertyName("status")]
    public string? InnerStatus { get; set; }

    [JsonPropertyName("affected_rows")]
    [JsonConverter(typeof(TolerantIntConverter))]
    public int AffectedRows { get; set; }

    [JsonPropertyName("seconds_behind_master")]
    [JsonConverter(typeof(TolerantIntConverter))]
    public int? SecondsBehindMaster { get; set; }
}
