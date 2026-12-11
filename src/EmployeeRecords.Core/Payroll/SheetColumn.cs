using System.Text.RegularExpressions;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Payroll;

public sealed record PayPeriod(string Label, int SortKey);

public sealed partial record SheetColumn(string Label, string HeaderText, bool MatchPrefix = false)
{
    private readonly string _key = Key(HeaderText);

    public string ValueIn(EmployeeRecord record) =>
        record.Details.FirstOrDefault(d => Matches(d.Label))?.Value ?? "";

    public bool IsIn(EmployeeRecord record) => record.Details.Any(d => Matches(d.Label));

    public void SetValueIn(EmployeeRecord record, string value)
    {
        var index = record.Details.FindIndex(d => Matches(d.Label));
        if (index >= 0)
            record.Details[index] = record.Details[index] with { Value = value };
        else
            record.Details.Add(new RecordField(HeaderText, value));
    }

    public bool Matches(string label)
    {
        var key = Key(label);
        return MatchPrefix ? key.StartsWith(_key, StringComparison.Ordinal) : key == _key;
    }

    private static string Key(string label) => NonAlphanumeric().Replace(TextFolding.Fold(label), "");

    [GeneratedRegex("[^a-z0-9%]+")]
    private static partial Regex NonAlphanumeric();
}
