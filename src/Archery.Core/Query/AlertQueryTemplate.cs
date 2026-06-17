namespace Archery.Core.Query;

public static class AlertQueryTemplate
{
    // 与现有 TS MCP 完全一致的告警 SQL 模板
    public const string Sql = @"
select * from
(
    select dd.service_name,dd.class_name,dd.method_name,count(1) as 'count' from
    (
        SELECT
        CASE WHEN notice_content LIKE '%服务:%'
             THEN TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(notice_content, '服务:', -1), ',', 1))
             ELSE NULL END AS service_name,
        CASE WHEN notice_content LIKE '%类名:%'
             THEN TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(notice_content, '类名:', -1), ',', 1))
             ELSE NULL END AS class_name,
        CASE WHEN notice_content LIKE '%方法:%'
             THEN TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(notice_content, '方法:', -1), ',', 1))
             ELSE NULL END AS method_name
        FROM notice_item
        WHERE alert_group_id=17
        and _timestamp >= '{timeStart}'
        AND _timestamp <= '{timeEnd}'
    ) dd where dd.class_name<>'action-log-*'
    group by dd.service_name,dd.class_name,dd.method_name
) aa order by aa.count desc limit 100
";

    public static string Build(string timeStart, string timeEnd)
        => Sql.Replace("{timeStart}", timeStart).Replace("{timeEnd}", timeEnd);
}
