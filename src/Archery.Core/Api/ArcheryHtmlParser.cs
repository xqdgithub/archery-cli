using System.Text.RegularExpressions;

namespace Archery.Core.Api;

public static partial class ArcheryHtmlParser
{
    public static List<string> ParseResourceGroups(string html)
    {
        var section = ExtractSelectSection(html, "group_name");
        if (section is null) return [];

        var options = OptionValueText().Matches(section);
        return options
            .Select(m => m.Groups[2].Value.Trim())
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static int? ParseGroupId(string html, string groupName)
    {
        var section = ExtractSelectSection(html, "group_name");
        if (section is null) return null;

        foreach (Match m in OptionWithGroupId1().Matches(section))
        {
            var value = m.Groups[1].Value;
            var groupId = m.Groups[2].Value;
            var text = m.Groups[3].Value.Trim();
            if (MatchesGroupName(groupName, value, text))
                return int.Parse(groupId);
        }

        foreach (Match m in OptionWithGroupId2().Matches(section))
        {
            var groupId = m.Groups[1].Value;
            var value = m.Groups[2].Value;
            var text = m.Groups[3].Value.Trim();
            if (MatchesGroupName(groupName, value, text))
                return int.Parse(groupId);
        }

        foreach (Match m in OptionValueText().Matches(section))
        {
            var value = m.Groups[1].Value;
            var text = m.Groups[2].Value.Trim();
            if (MatchesGroupName(groupName, value, text) && value.All(char.IsDigit))
                return int.Parse(value);
        }

        return null;
    }

    private static bool MatchesGroupName(string groupName, string value, string text)
        => text.Equals(groupName, StringComparison.OrdinalIgnoreCase)
           || value.Equals(groupName, StringComparison.OrdinalIgnoreCase);

    private static string? ExtractSelectSection(string html, string selectId)
    {
        var match = SelectSection().Match(html);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex("""id="group_name"[^>]*>(.*?)</select>""", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex SelectSection();

    [GeneratedRegex("""<option[^>]*value="([^"]+)"[^>]*group[-_]id="(\d+)"[^>]*>([^<]*)</option>""", RegexOptions.IgnoreCase)]
    private static partial Regex OptionWithGroupId1();

    [GeneratedRegex("""<option[^>]*group[-_]id="(\d+)"[^>]*value="([^"]+)"[^>]*>([^<]*)</option>""", RegexOptions.IgnoreCase)]
    private static partial Regex OptionWithGroupId2();

    [GeneratedRegex("""<option[^>]*value="([^"]+)"[^>]*>([^<]+)</option>""", RegexOptions.IgnoreCase)]
    private static partial Regex OptionValueText();
}
