using Archery.Core.Config;

namespace Archery.Core.FastQuery;

public static class FastQueryDefaults
{
    public const string PmsHotelDbName = "pms-hotel-db";
    public const string ReportDocumentSourceName = "report-document-source";

    public static IReadOnlyList<string> BuiltinNames { get; } =
    [
        PmsHotelDbName,
        ReportDocumentSourceName
    ];

    public static IReadOnlyList<FastQueryEntry> CreateBuiltinEntries()
    {
        var now = DateTime.Now;
        return
        [
            new FastQueryEntry
            {
                Name = PmsHotelDbName,
                Description = "查询酒店所在 PMS 数据库",
                InstanceName = "OL_SET_PMS_RO",
                DbName = "pms_master",
                SqlContent = """
                    select h.hotel_code,h.hotel_name,h.one_version,ifnull(d.database_name,'--') as database_name
                    from pms_hotel h
                    left join pms_hotel_database d on d.unit_cd=h.hotel_code and d.database_tag='pms_core'
                    where (h.hotel_code in ({{hotel_code}}) or hotel_name in ({{hotel_code}}))
                      and (ifnull(d.database_type,'')='' or ifnull(d.database_type,'')='WRITEABLE')
                    """,
                LimitNumber = 100,
                DefaultOutputMode = OutputMode.Full,
                DefaultDisplayTitle = "酒店所在数据库",
                CreatedAt = now,
                UpdatedAt = now
            },
            new FastQueryEntry
            {
                Name = ReportDocumentSourceName,
                Description = "查询报表数据源",
                InstanceName = "OL_SET_PMS_RO",
                DbName = "pms_base",
                SqlContent = "select document_code,source_code from report_document_source where document_code='{{document_code}}'",
                LimitNumber = 100,
                DefaultOutputMode = OutputMode.Full,
                DefaultDisplayTitle = "报表数据源",
                CreatedAt = now,
                UpdatedAt = now
            }
        ];
    }
}
