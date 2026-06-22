using System.Text;
using Archery.Core.Config;
using Archery.Core.QuickQuery;

namespace ArcheryCli.Services;

public class QuickQuerySkillGenerator
{
    public required QuickQueryService QuickQueryService { get; set; }

    public void GenerateToDirectory(string templateSourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        var referenceDest = Path.Combine(destDir, "reference");
        Directory.CreateDirectory(referenceDest);

        var store = QuickQueryService.Load();
        var entries = store.Queries.Values.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();

        var skillTemplatePath = Path.Combine(templateSourceDir, "SKILL.md.template");
        var catalogTemplatePath = Path.Combine(templateSourceDir, "reference", "catalog.md.template");
        if (!File.Exists(skillTemplatePath) || !File.Exists(catalogTemplatePath))
            throw new FileNotFoundException("找不到 archery-quick-query 模板文件");

        var skillTemplate = File.ReadAllText(skillTemplatePath);
        var catalogTemplate = File.ReadAllText(catalogTemplatePath);

        var queryNames = entries.Select(e => $"{e.Name}: {e.Description}").ToList();
        var namesSummary = queryNames.Count == 0
            ? "none configured yet"
            : string.Join("; ", queryNames.Take(10)) + (queryNames.Count > 10 ? "; ..." : "");

        File.WriteAllText(
            Path.Combine(destDir, "SKILL.md"),
            skillTemplate
                .Replace("{{QUERY_COUNT}}", entries.Count.ToString())
                .Replace("{{QUERY_NAMES}}", namesSummary)
                .Replace("{{GENERATED_AT}}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

        File.WriteAllText(
            Path.Combine(referenceDest, "catalog.md"),
            catalogTemplate
                .Replace("{{QUERY_COUNT}}", entries.Count.ToString())
                .Replace("{{GENERATED_AT}}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                .Replace("{{CATALOG_BODY}}", BuildCatalogBody(entries)));

        CopyStaticReferenceFiles(Path.Combine(templateSourceDir, "reference"), referenceDest);
    }

    private static void CopyStaticReferenceFiles(string templateReferenceDir, string destReferenceDir)
    {
        if (!Directory.Exists(templateReferenceDir))
            return;

        foreach (var file in Directory.GetFiles(templateReferenceDir))
        {
            var fileName = Path.GetFileName(file);
            if (fileName.EndsWith(".template", StringComparison.OrdinalIgnoreCase))
                continue;

            File.Copy(file, Path.Combine(destReferenceDir, fileName), overwrite: true);
        }
    }

    private static string BuildCatalogBody(IReadOnlyList<QuickQueryEntry> entries)
    {
        if (entries.Count == 0)
        {
            return """
                   当前无快捷查询。

                   添加示例：

                   ```bash
                   archery quick-query add my-query \
                     --desc "描述" \
                     --instance RZ_BJ_OPS_ADMIN \
                     --db devops_center \
                     --sql "SELECT 1"
                   ```

                   添加后运行 `archery init --force` 刷新本 skill。
                   """;
        }

        var sb = new StringBuilder();
        foreach (var entry in entries)
        {
            var placeholders = PlaceholderResolver.ExtractPlaceholders(entry.SqlContent);
            var output = entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "config default";
            var paramExample = placeholders.Count > 0
                ? " --param " + placeholders[0] + "=VALUE"
                : "";
            var sqlPreview = entry.SqlContent.Length <= 120
                ? entry.SqlContent
                : entry.SqlContent[..117] + "...";

            sb.AppendLine($"### {entry.Name} — {entry.Description}");
            sb.AppendLine();
            sb.AppendLine("| 属性 | 值 |");
            sb.AppendLine("|------|-----|");
            sb.AppendLine($"| Instance | {entry.InstanceName} |");
            sb.AppendLine($"| DB | {entry.DbName} |");
            sb.AppendLine($"| 占位符 | {(placeholders.Count == 0 ? "(无)" : string.Join(", ", placeholders.Select(p => $"`{p}`")))} |");
            sb.AppendLine($"| 默认输出 | {output} |");
            sb.AppendLine($"| 默认标题 | {entry.DefaultDisplayTitle ?? "-"} |");
            sb.AppendLine();
            sb.AppendLine("```bash");
            sb.AppendLine($"archery quick-query {entry.Name}{paramExample}");
            sb.AppendLine($"archery quick-query show {entry.Name}   # 查看完整 SQL");
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("SQL 预览：");
            sb.AppendLine();
            sb.AppendLine("```sql");
            sb.AppendLine(sqlPreview);
            sb.AppendLine("```");
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}
