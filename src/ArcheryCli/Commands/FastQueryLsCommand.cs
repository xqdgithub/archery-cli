using System.Text.Json;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query ls", Description = "列出已保存的快捷查询")]
public partial class FastQueryLsCommand : ICommand
{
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

        await console.Output.WriteLineAsync($"{"NAME",-16}{"DESCRIPTION",-20}{"INSTANCE",-20}{"DB",-16}{"OUTPUT"}");
        foreach (var entry in entries)
        {
            var output = entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "-";
            await console.Output.WriteLineAsync(
                $"{Truncate(entry.Name, 16),-16}{Truncate(entry.Description, 20),-20}{Truncate(entry.InstanceName, 20),-20}{Truncate(entry.DbName, 16),-16}{output}");
        }
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..(max - 3)] + "...";
}
