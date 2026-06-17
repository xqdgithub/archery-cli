using System.Text.Json;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query ls", Description = "列出已保存的快捷查询")]
public partial class FastQueryLsCommand : ICommand
{
    private const string ColName = "NAME";
    private const string ColDescription = "DESCRIPTION";
    private const string ColInstance = "INSTANCE";
    private const string ColDB = "DB";
    private const string ColOutput = "OUTPUT";
    private const int ColSpacing = 2; // 列间距

    [CommandOption("json", Description = "输出 JSON")]
    public bool Json { get; set; }

    public required FastQueryService FastQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = FastQueryService.Load();
        var entries = store.Queries.Values.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();

        if (Json)
        {
            await console.Output.WriteLineAsync(JsonSerializer.Serialize(entries));
            return;
        }

        if (entries.Count == 0)
        {
            await console.Output.WriteLineAsync("当前无快捷查询。使用 archery fast-query add <name> 添加。");
            return;
        }

        // 动态计算列宽，确保所有内容完整显示
        var nameWidth = Math.Max(ColName.Length, entries.Max(e => e.Name.Length));
        var descWidth = Math.Max(ColDescription.Length, entries.Max(e => e.Description.Length));
        var instWidth = Math.Max(ColInstance.Length, entries.Max(e => e.InstanceName.Length));
        var dbWidth = Math.Max(ColDB.Length, entries.Max(e => e.DbName.Length));

        // 表头
        await console.Output.WriteLineAsync(
            $"{ColName.PadRight(nameWidth)}{Spacer()}{ColDescription.PadRight(descWidth)}{Spacer()}{ColInstance.PadRight(instWidth)}{Spacer()}{ColDB.PadRight(dbWidth)}{Spacer()}{ColOutput}");

        // 分隔线
        var totalWidth = nameWidth + descWidth + instWidth + dbWidth + ColOutput.Length + ColSpacing * 4;
        await console.Output.WriteLineAsync(new string('-', totalWidth));

        // 数据行
        foreach (var entry in entries)
        {
            var output = entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "-";
            await console.Output.WriteLineAsync(
                $"{entry.Name.PadRight(nameWidth)}{Spacer()}{entry.Description.PadRight(descWidth)}{Spacer()}{entry.InstanceName.PadRight(instWidth)}{Spacer()}{entry.DbName.PadRight(dbWidth)}{Spacer()}{output}");
        }
    }

    private static string Spacer() => new(' ', ColSpacing);
}
