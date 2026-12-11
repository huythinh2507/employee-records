using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Payroll;

namespace EmployeeRecords.Core.Tests;

public class LeaveSheetTests
{
    [Fact]
    public void Columns_read_entitlement_whatever_its_year_and_each_month()
    {
        var record = Record("DANH SÁCH NHÂN VIÊN NGHỈ PHÉP NĂM 2030",
            new RecordField("PN CÓ 2030", "14"),
            new RecordField("THÁNG 1", "0"),
            new RecordField("THÁNG 10", "1"),
            new RecordField("SỐ NGÀY ĐÃ NGHỈ", "5"),
            new RecordField("CÒN LẠI", "9"));

        Assert.True(LeaveSheet.IsLeaveRecord(record));
        Assert.Equal("14", Column("PN có").ValueIn(record));
        Assert.Equal("0", Column("T1").ValueIn(record));
        Assert.Equal("1", Column("T10").ValueIn(record));
        Assert.Equal("", Column("T11").ValueIn(record));
        Assert.Equal("9", Column("Còn lại").ValueIn(record));
    }

    [Fact]
    public void IsLeaveRecord_is_false_for_payroll_rows()
    {
        Assert.False(LeaveSheet.IsLeaveRecord(Record("BẢNG THANH TOÁN LƯƠNG", new RecordField("LƯƠNG THỰC NHẬN", "1"))));
    }

    [Fact]
    public void Period_reads_year_from_title_or_entitlement_header()
    {
        Assert.Equal(new PayPeriod("2030", 2030), LeaveSheet.Period(Record("DANH SÁCH NGHỈ PHÉP NĂM 2030")));
        Assert.Equal(new PayPeriod("2031", 2031), LeaveSheet.Period(Record("PN", new RecordField("PN CÓ 2031", "14"))));
    }

    private static SheetColumn Column(string label) => LeaveSheet.Columns.Single(c => c.Label == label);

    private static EmployeeRecord Record(string title, params RecordField[] details) => new()
    {
        FullName = "Nguyễn Văn Một",
        DocumentTitle = title,
        Details = [.. details],
    };
}
