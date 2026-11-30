using EmployeeRecords.Core.Parsing;

namespace EmployeeRecords.Core.Tests;

public class TableRecordParserTests
{
    private readonly TableRecordParser _parser = new();

    [Fact]
    public void Parse_reads_rows_under_the_header_and_keeps_the_document_title()
    {
        var table = Table(
            ["CÔNG TY TNHH MẪU"],
            ["DANH SÁCH NHÂN VIÊN NHẬN PHỤ CẤP"],
            ["THỜI GIAN: THÁNG 1 NĂM 2030"],
            ["STT", "Họ Và Tên", "Số CCCD", "Chức Vụ", "Thành tiền (VNĐ)", "Ký nhận"],
            ["01", "Trần Văn Một", "001200000001", "Công nhân", "100,000", "signature"],
            ["02", "Lê Thị Hai", "001200000002", "Kế toán", "200,000", ""],
            ["", "", "", "TỔNG CỘNG", "300,000", ""]);

        var records = _parser.Parse(table, "sample.pdf");

        Assert.Equal(2, records.Count);
        var first = records[0];
        Assert.Equal("Trần Văn Một", first.FullName);
        Assert.Equal("001200000001", first.CitizenId);
        Assert.Equal("Công nhân", first.Position);
        Assert.Equal("DANH SÁCH NHÂN VIÊN NHẬN PHỤ CẤP - THỜI GIAN: THÁNG 1 NĂM 2030", first.DocumentTitle);
        Assert.Equal("sample.pdf", first.SourceFile);
        var detail = Assert.Single(first.Details);
        Assert.Equal("Thành tiền (VNĐ)", detail.Label);
        Assert.Equal("100,000", detail.Value);
    }

    [Fact]
    public void Parse_tolerates_ocr_noise_in_headers()
    {
        var table = Table(
            ["STT", "Họ Và Tên", "Số CCCD", "Chức i Vụ", "Ký . ~ nhận"],
            ["01", "Trần Văn Một", "001200000001", "Công nhân", "scribble"]);

        var record = Assert.Single(_parser.Parse(table, "scan.pdf"));

        Assert.Equal("Công nhân", record.Position);
        Assert.Empty(record.Details);
    }

    [Fact]
    public void Parse_restores_leading_zero_dropped_by_spreadsheets()
    {
        var table = Table(
            ["Họ tên", "CCCD"],
            ["Trần Văn Một", "12000000019"]);

        var record = Assert.Single(_parser.Parse(table, "list.xlsx"));

        Assert.Equal("012000000019", record.CitizenId);
    }

    [Fact]
    public void Parse_skips_signature_rows_after_the_table()
    {
        var table = Table(
            ["STT", "Họ và tên", "CCCD", "Chức vụ", "Ghi chú", "Số tiền"],
            ["1", "Trần Văn Một", "001200000001", "Công nhân", "", "1"],
            ["", "Người lập biểu", "", "Kế toán trưởng", "", ""]);

        var record = Assert.Single(_parser.Parse(table, "list.xlsx"));

        Assert.Equal("Trần Văn Một", record.FullName);
    }

    [Fact]
    public void Parse_handles_several_tables_with_their_own_titles()
    {
        var table = Table(
            ["DANH SÁCH A"],
            ["STT", "Họ và tên", "CCCD", "Chức vụ"],
            ["1", "Trần Văn Một", "001200000001", "Công nhân"],
            ["DANH SÁCH B"],
            ["STT", "Họ và tên", "CCCD", "Kỳ lương"],
            ["1", "Lê Thị Hai", "001200000002", "T05/2030"]);

        var records = _parser.Parse(table, "multi.pdf");

        Assert.Equal(["DANH SÁCH A", "DANH SÁCH B"], records.Select(r => r.DocumentTitle));
        Assert.Equal("T05/2030", Assert.Single(records[1].Details).Value);
    }

    [Fact]
    public void Parse_returns_nothing_without_a_header_row()
    {
        var table = Table(["Trần Văn Một", "001200000001"]);

        Assert.Empty(_parser.Parse(table, "loose.xlsx"));
    }

    private static SourceTable Table(params string[][] rows) => new("Sheet1", rows);
}
