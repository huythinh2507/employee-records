using System.Text;
using EmployeeRecords.Core.Parsing;

namespace EmployeeRecords.Core.Tests;

public class SpreadsheetReaderTests
{
    [Fact]
    public void Read_parses_csv_rows_with_vietnamese_text()
    {
        const string csv = "Họ và tên,Số CCCD,Chức vụ\nTrần Văn Một,001200000001,Công nhân\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray());

        var table = Assert.Single(new SpreadsheetReader().Read(stream, "list.csv"));
        var records = new TableRecordParser().Parse(table, "list.csv");

        var record = Assert.Single(records);
        Assert.Equal("Trần Văn Một", record.FullName);
        Assert.Equal("001200000001", record.CitizenId);
        Assert.Equal("Công nhân", record.Position);
    }
}
