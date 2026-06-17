using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query remove", Description = "删除快捷查询")]
public partial class FastQueryRemoveCommand : ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    public required FastQueryService FastQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = FastQueryService.Load();
        FastQueryService.Remove(store, Name);
        await console.Output.WriteLineAsync($"快捷查询已删除: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}
