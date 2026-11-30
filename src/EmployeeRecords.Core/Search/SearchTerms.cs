using System.Text.RegularExpressions;

namespace EmployeeRecords.Core.Search;

public static partial class SearchTerms
{
    private const int MaxTerms = 8;

    public static IReadOnlyList<string> Parse(string? query) =>
        Separators().Split(TextFolding.Fold(query))
            .Where(t => t.Length > 0)
            .Distinct()
            .Take(MaxTerms)
            .ToList();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Separators();
}
