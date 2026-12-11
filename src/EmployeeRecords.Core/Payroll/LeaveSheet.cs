using System.Text.RegularExpressions;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Payroll;

// Columns of the PN (annual leave) sheet, one record per employee per year.
public static partial class LeaveSheet
{
    // The header carries the year, e.g. "PN có 2026".
    private static readonly SheetColumn Entitlement = new("PN có", "PN có", MatchPrefix: true);
    private static readonly SheetColumn DaysTaken = new("Đã nghỉ", "Số ngày đã nghỉ");

    public static readonly IReadOnlyList<SheetColumn> Columns =
    [
        Entitlement,
        .. Enumerable.Range(1, 12).Select(m => new SheetColumn($"T{m}", $"Tháng {m}")),
        DaysTaken,
        new("Còn lại", "Còn lại"),
    ];

    public static bool IsLeaveRecord(EmployeeRecord record) => Entitlement.IsIn(record) && DaysTaken.IsIn(record);

    public static PayPeriod Period(EmployeeRecord record)
    {
        var match = Year().Match(TextFolding.Fold(record.DocumentTitle));
        if (!match.Success)
        {
            var entitlementLabel = record.Details.FirstOrDefault(d => Entitlement.Matches(d.Label))?.Label;
            match = TrailingYear().Match(entitlementLabel ?? "");
        }
        if (match.Success)
        {
            var year = int.Parse(match.Groups["year"].Value);
            return new PayPeriod(year.ToString(), year);
        }
        return new PayPeriod(record.ImportedAt.ToLocalTime().ToString("yyyy-MM-dd"), 0);
    }

    [GeneratedRegex(@"\bnam\s+(?<year>\d{4})\b")]
    private static partial Regex Year();

    [GeneratedRegex(@"(?<year>\d{4})\s*$")]
    private static partial Regex TrailingYear();
}
