using Archery.Core.Instance;
using Archery.Core.Models;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("database search", Description = "搜索数据库（模糊/正则；默认 --db-type mysql --type slave）")]
public partial class DatabaseSearchCommand : ICommand
{
    [CommandParameter(0, Name = "pattern", Description = "搜索模式")]
    public string? Pattern { get; set; }

    [CommandOption("pattern", 'p', Description = "搜索模式（与 positional 二选一）")]
    public string? PatternOption { get; set; }

    [CommandOption("regex", Description = "使用正则表达式匹配")]
    public bool Regex { get; set; }

    [CommandOption("db-type", Description = "数据库引擎类型，默认 mysql；all=不过滤")]
    public string DbType { get; set; } = InstanceTypeFilter.DefaultDbType;

    [CommandOption("type", Description = "实例角色类型，默认 slave；all=不过滤")]
    public string Type { get; set; } = InstanceTypeFilter.DefaultInstanceType;

    [CommandOption("instance", Description = "限定实例范围")]
    public string? Instance { get; set; }

    [CommandOption("refresh", Description = "过期时自动刷新缓存")]
    public bool Refresh { get; set; } = true;

    [CommandOption("table", Description = "表格输出")]
    public bool Table { get; set; }

    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var pattern = PatternOption ?? Pattern;
        if (string.IsNullOrWhiteSpace(pattern))
        {
            await console.Error.WriteLineAsync("错误: 请提供搜索模式，例如 archery database search devops");
            return;
        }

        var dbTypeFilter = InstanceTypeFilter.NormalizeDbTypeFilter(DbType);
        var instanceTypeFilter = InstanceTypeFilter.NormalizeInstanceTypeFilter(Type);
        var catalog = await CatalogService.GetCatalogAsync(Refresh);
        List<DatabaseSearchResult> results;
        try
        {
            results = CatalogService.SearchDatabases(catalog, pattern, Regex, Instance, dbTypeFilter, instanceTypeFilter);
        }
        catch (ArgumentException ex)
        {
            await console.Error.WriteLineAsync("错误: " + ex.Message);
            return;
        }

        if (Table)
        {
            await console.Output.WriteLineAsync($"{"DATABASE",-30} {"INSTANCE",-30} {"DB_TYPE",-10} {"INSTANCE_TYPE"}");
            foreach (var row in results)
                await console.Output.WriteLineAsync($"{row.Database,-30} {row.InstanceName,-30} {row.DbType,-10} {row.InstanceType}");
            return;
        }

        await CommandOutputHelper.WriteJsonAsync(console, new
        {
            pattern,
            regex = Regex,
            dbType = dbTypeFilter ?? "all",
            type = instanceTypeFilter ?? "all",
            instance = Instance,
            count = results.Count,
            updatedAt = catalog.UpdatedAt,
            results
        });
    }
}
