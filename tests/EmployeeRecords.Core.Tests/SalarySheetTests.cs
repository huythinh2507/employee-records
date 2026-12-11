using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Payroll;

namespace EmployeeRecords.Core.Tests;

public class SalarySheetTests
{
    [Fact]
    public void Value_matches_imported_labels_ignoring_case_accents_and_line_breaks()
    {
        var record = Record("BẢNG THANH TOÁN LƯƠNG - THÁNG 10/2030",
            new RecordField("LƯƠNG CB", "5974640"),
            new RecordField("TỔNG GIỜ TĂNG CA (HỆ SỐ 1.5) CA 1.5", "15"),
            new RecordField("KHẤU TRỪ BHXH (8%)", "477971"),
            new RecordField("KHẤU TRỪ", "627337"),
            new RecordField("LƯƠNG THỰC NHẬN", "14441000"));

        Assert.True(SalarySheet.IsSalaryRecord(record));
        Assert.Equal("5974640", Column("Lương CB").ValueIn(record));
        Assert.Equal("15", Column("Tổng giờ tăng ca (hệ số 1.5)").ValueIn(record));
        Assert.Equal("477971", Column("Khấu trừ BHXH (8%)").ValueIn(record));
        Assert.Equal("627337", Column("Tổng khấu trừ").ValueIn(record));
        Assert.Equal("", Column("Tiền ca đêm").ValueIn(record));
    }

    [Fact]
    public void IsSalaryRecord_requires_net_pay()
    {
        Assert.False(SalarySheet.IsSalaryRecord(Record("DANH SÁCH NHÂN VIÊN", new RecordField("LƯƠNG CB", "1"))));
    }

    [Theory]
    [InlineData("BẢNG THANH TOÁN LƯƠNG - THÁNG 10/2030", 2030, 10)]
    [InlineData("DANH SÁCH - THỜI GIAN: THÁNG 1 NĂM 2030", 2030, 1)]
    public void Month_reads_month_and_year_from_title(string title, int year, int month)
    {
        Assert.Equal(new SalaryMonth(year, month), SalarySheet.Month(Record(title)));
    }

    [Theory]
    [InlineData("IN BL")]
    [InlineData("THÁNG 13/2030")]
    public void Month_is_null_without_a_valid_month(string title)
    {
        Assert.Null(SalarySheet.Month(Record(title)));
    }

    private static SheetColumn Column(string label) => SalarySheet.Columns.Single(c => c.Label == label);

    private static EmployeeRecord Record(string title, params RecordField[] details) => new()
    {
        FullName = "Nguyễn Văn Một",
        DocumentTitle = title,
        Details = [.. details],
    };
}
