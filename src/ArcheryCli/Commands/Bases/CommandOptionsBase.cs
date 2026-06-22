using CliFx.Binding;

namespace ArcheryCli.Commands.Bases;

public abstract class ConnectionOptionsBase
{
    [CommandOption("instance", Description = "实例名称")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public string? Db { get; set; }

    [CommandOption("schema", Description = "Schema 名")]
    public string? Schema { get; set; }

    [CommandOption("table", Description = "表名")]
    public string? Table { get; set; }
}

public abstract class SqlOptionsBase : ConnectionOptionsBase
{
    [CommandOption("sql", Description = "SQL 内容")]
    public string? Sql { get; set; }

    [CommandOption("limit", Description = "返回行数上限")]
    public int? Limit { get; set; }
}

public abstract class QueryOutputOptionsBase : ConnectionOptionsBase
{
    [CommandOption("full", Description = "输出完整 JSON")]
    public bool Full { get; set; }

    [CommandOption("file", Description = "保存到文件并输出路径")]
    public bool File { get; set; }

    [CommandOption("display", Description = "推送 Display 服务")]
    public bool Display { get; set; }

    [CommandOption("title", Description = "Tab 标题")]
    public string? Title { get; set; }

    [CommandOption("session-id", Description = "更新已有 Tab")]
    public string? SessionId { get; set; }

    [CommandOption("custom-info", Description = "自定义额外信息 (key=value)")]
    public IReadOnlyList<string>? CustomInfo { get; set; }
}

public abstract class QuickQueryManageOptionsBase : SqlOptionsBase
{
    [CommandOption("desc", Description = "描述")]
    public string? Desc { get; set; }

    [CommandOption("output", Description = "默认输出: full, file, display")]
    public string? Output { get; set; }

    [CommandOption("title", Description = "Display 默认 Tab 标题")]
    public string? Title { get; set; }
}
