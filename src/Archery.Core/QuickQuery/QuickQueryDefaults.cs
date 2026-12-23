using Archery.Core.Config;

namespace Archery.Core.QuickQuery;

public static class QuickQueryDefaults
{
    public const string PmsHotelDbName = "pms-hotel-db";
    public const string ReportDocumentSourceName = "report-document-source";
    public const string AlertOverviewName = "alert-overview";

    public static IReadOnlyList<string> BuiltinNames { get; } =
    [
        PmsHotelDbName,
        ReportDocumentSourceName,
        AlertOverviewName
    ];

    public static IReadOnlyList<QuickQueryEntry> CreateBuiltinEntries()
    {
        var now = DateTime.Now;
        return
        [
            new QuickQueryEntry
            {
                Name = PmsHotelDbName,
                Description = "查询酒店所在 PMS 数据库",
                InstanceName = "OL_SET_PMS_RO",
                DbName = "pms_master",
                SqlContent = """
                    select h.hotel_code,h.hotel_name,h.one_version,ifnull(d.database_name,'--') as database_name
                    from pms_hotel h
                    left join pms_hotel_database d on d.unit_cd=h.hotel_code and d.database_tag='pms_core'
                    where (h.hotel_code in ({{hotel}}) or hotel_name in ({{hotel}}))
                      and (ifnull(d.database_type,'')='' or ifnull(d.database_type,'')='WRITEABLE')
                    """,
                LimitNumber = 100,
                DefaultOutputMode = OutputMode.Full,
                DefaultDisplayTitle = "酒店所在数据库",
                CreatedAt = now,
                UpdatedAt = now
            },
            new QuickQueryEntry
            {
                Name = ReportDocumentSourceName,
                Description = "查询报表数据源",
                InstanceName = "OL_SET_PMS_RO",
                DbName = "pms_base",
                SqlContent = "select document_code,source_code from report_document_source where document_code='{{code}}'",
                LimitNumber = 100,
                DefaultOutputMode = OutputMode.Full,
                DefaultDisplayTitle = "报表数据源",
                CreatedAt = now,
                UpdatedAt = now
            },
            new QuickQueryEntry
            {
                Name = AlertOverviewName,
                Description = "查询告警总览（按时间范围统计告警）",
                InstanceName = "RZ_BJ_OPS_ADMIN",
                DbName = "devops_center",
                SqlContent = """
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
                            WHERE alert_group_id in (9,17)
                            and _timestamp >= '{{timeStart}}'
                            AND _timestamp <= '{{timeEnd}}'
                        ) dd where dd.class_name<>'action-log-*'
                        group by dd.service_name,dd.class_name,dd.method_name
                    ) aa order by aa.count desc limit 100
                    """,
                LimitNumber = 100,
                DefaultOutputMode = OutputMode.Full,
                DefaultDisplayTitle = "告警总览",
                CreatedAt = now,
                UpdatedAt = now
            }
        ];
    }
}
