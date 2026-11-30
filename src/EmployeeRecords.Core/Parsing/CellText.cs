using System.Text.RegularExpressions;

namespace EmployeeRecords.Core.Parsing;

internal static partial class CellText
{
    public static string Clean(string? text) =>
        text is null ? "" : Spaces().Replace(Noise().Replace(text, " "), " ").Trim();

    public static string Digits(string? text) => text is null ? "" : NonDigits().Replace(text, "");

    [GeneratedRegex(@"[|\[\]{}_“”""~\p{Lm}\p{Sk}]")]
    private static partial Regex Noise();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}
