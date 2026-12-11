using System.Text.RegularExpressions;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Payroll;

public sealed record SalaryMonth(int Year, int Month);

// Columns "Lương CB" through "Lương thực nhận" of the IN BL payroll sheet.
public static partial class SalarySheet
{
    public static readonly IReadOnlyList<SheetColumn> Columns =
    [
        new("Lương CB", "Lương CB"),
        new("Thưởng", "Thưởng"),
        new("Tổng giờ công làm việc", "Tổng giờ công làm việc"),
        new("Tổng giờ phép hưởng lương", "Tổng giờ phép hưởng lương"),
        new("Giờ ca đêm", "Giờ ca đêm"),
        new("Tổng giờ tăng ca (hệ số 1.5)", "Tổng giờ tăng ca (hệ số 1.5) ca 1.5"),
        new("Tiền con nhỏ", "Tiền con nhỏ"),
        new("TC thâm niên", "TC thâm niên"),
        new("Tiền ca đêm", "Tiền ca đêm"),
        new("Tổng tiền giờ công làm việc", "Tổng tiền giờ công làm việc"),
        new("Tổng tiền phép hưởng lương", "Tổng tiền phép hưởng lương"),
        new("Tiền tăng ca", "Tiền tăng ca"),
        new("Cộng", "Cộng"),
        new("Công ty đóng BHXH 14.5%", "Công ty đóng BHXH 14.5%"),
        new("Công ty đóng BHYT 3%", "Công ty đóng BHYT 3%"),
        new("Công ty đóng OĐ-TS 3%", "Công ty đóng OĐ-TS 3%"),
        new("Công ty đóng BHTN 1%", "Công ty đóng BHTN 1%"),
        new("Khấu trừ BHXH (8%)", "Khấu trừ BHXH (8%)"),
        new("Khấu trừ BHYT (1.5%)", "Khấu trừ BHYT (1.5%)"),
        new("Khấu trừ BHTN (1%)", "Khấu trừ BHTN (1%)"),
        new("Tổng khấu trừ", "Khấu trừ"),
        new("Thưởng năng suất", "Thưởng năng suất"),
        new("Hỗ trợ xăng xe", "Hỗ trợ xăng xe"),
        new("Lương thực nhận", "Lương thực nhận"),
    ];

    public static bool IsSalaryRecord(EmployeeRecord record) => Columns[^1].IsIn(record);

    public static SalaryMonth? Month(EmployeeRecord record)
    {
        var match = MonthYear().Match(TextFolding.Fold(record.DocumentTitle));
        if (!match.Success)
            return null;
        var month = int.Parse(match.Groups["month"].Value);
        return month is >= 1 and <= 12 ? new SalaryMonth(int.Parse(match.Groups["year"].Value), month) : null;
    }

    [GeneratedRegex(@"thang\s*(?<month>\d{1,2})\s*(?:[/.\-]|\s+nam\s+)\s*(?<year>\d{4})")]
    private static partial Regex MonthYear();
}
