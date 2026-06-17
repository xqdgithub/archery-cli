using System.Linq;
using System.Text.Json;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Config;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query show", Description = "查看快捷查询详情")]
public partial class FastQueryShowCommand : ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    [CommandOption("json", Description = "输出 JSON")]
    public bool Json { get; set; }

    public required FastQueryService FastQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = FastQueryService.Load();
        var entry = FastQueryService.Get(store, Name);

        if (Json)
        {
            var payload = new
            {
                entry,
                placeholders = PlaceholderResolver.ExtractPlaceholders(entry.SqlContent)
            };
            await console.Output.WriteLineAsync(JsonSerializer.Serialize(payload));
            return;
        }

        var placeholders = PlaceholderResolver.ExtractPlaceholders(entry.SqlContent);
        await console.Output.WriteLineAsync($"Name:        {entry.Name}");
        await console.Output.WriteLineAsync($"Description: {entry.Description}");
        await console.Output.WriteLineAsync($"Instance:    {entry.InstanceName}");
        await console.Output.WriteLineAsync($"DB:          {entry.DbName}");
        await console.Output.WriteLineAsync($"Schema:      {entry.SchemaName}");
        await console.Output.WriteLineAsync($"Table:       {entry.TableName}");
        await console.Output.WriteLineAsync($"Limit:       {entry.LimitNumber}");
        await console.Output.WriteLineAsync($"Output:      {entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "-"}");
        await console.Output.WriteLineAsync($"Title:       {entry.DefaultDisplayTitle ?? "-"}");
        await console.Output.WriteLineAsync($"Placeholders:{(placeholders.Count == 0 ? " (无)" : " " + string.Join(", ", placeholders))}");
        await console.Output.WriteLineAsync($"Created:     {entry.CreatedAt:yyyy-MM-dd HH:mm:ss}");
        await console.Output.WriteLineAsync($"Updated:     {entry.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
        await console.Output.WriteLineAsync("SQL:");
        await console.Output.WriteLineAsync(entry.SqlContent);

        // 输出示例命令
        await console.Output.WriteLineAsync();
        await console.Output.WriteLineAsync("示例命令:");
        var exampleCmd = BuildExampleCommand(entry, placeholders);
        await console.Output.WriteLineAsync($"  {exampleCmd}");
    }

    private static string BuildExampleCommand(FastQueryEntry entry, IReadOnlyList<string> placeholders)
    {
        var cmd = $"archery fast-query {entry.Name}";
        if (placeholders.Count > 0)
        {
            var paramFlags = string.Join(" ", placeholders.Select(p => $"--param {p}=<value>"));
            cmd = $"{cmd} {paramFlags}";
        }

        var outputFlag = entry.DefaultOutputMode switch
        {
            OutputMode.Display => "--display",
            OutputMode.File => "--file",
            OutputMode.Full => "--full",
            _ => null
        };

        if (outputFlag is not null)
            cmd = $"{cmd} {outputFlag}";

        if (entry.DefaultOutputMode == OutputMode.Display && !string.IsNullOrWhiteSpace(entry.DefaultDisplayTitle))
            cmd = $"{cmd} --title \"{entry.DefaultDisplayTitle}\"";

        return cmd;
    }
}
