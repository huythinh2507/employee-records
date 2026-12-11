using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Payroll;

namespace EmployeeRecords.Core.Tests;

public class NumberTextTests
{
    [Theory]
    [InlineData("5974640", "5.974.640")]
    [InlineData("622,358.33", "622.358")]
    [InlineData("12.5", "12,5")]
    [InlineData("-2.5", "-2,5")]
    [InlineData("2026-01-02", "2026-01-02")]
    public void Format_shows_numbers_the_vietnamese_way(string stored, string shown)
    {
        Assert.Equal(shown, NumberText.Format(stored));
    }

    [Theory]
    [InlineData("5.974.640", "5974640")]
    [InlineData("12,5", "12.5")]
    [InlineData(" 8 ", "8")]
    [InlineData("nghỉ ốm", "nghỉ ốm")]
    public void Parse_reads_vietnamese_numbers_back_to_invariant(string typed, string stored)
    {
        Assert.Equal(stored, NumberText.Parse(typed));
    }

    [Fact]
    public void SetValueIn_replaces_a_matching_detail_or_adds_one()
    {
        var record = new EmployeeRecord { Details = [new RecordField("LƯƠNG CB", "1")] };
        var baseSalary = SalarySheet.Columns.Single(c => c.Label == "Lương CB");
        var bonus = SalarySheet.Columns.Single(c => c.Label == "Thưởng");

        baseSalary.SetValueIn(record, "2");
        bonus.SetValueIn(record, "3");

        Assert.Equal([new RecordField("LƯƠNG CB", "2"), new RecordField("Thưởng", "3")], record.Details);
    }
}
