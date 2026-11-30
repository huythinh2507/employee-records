using EmployeeRecords.Core.Parsing;

namespace EmployeeRecords.Core.Tests;

public class PageTableBuilderTests
{
    private readonly PageTableBuilder _builder = new();

    [Fact]
    public void Build_places_words_into_grid_cells_and_keeps_heading_lines()
    {
        var words = new List<OcrWord>
        {
            Word("DANH", 10, 10), Word("SÁCH", 60, 10),
            Word("Họ", 110, 110), Word("tên", 140, 110), Word("CCCD", 310, 110),
            Word("Trần", 110, 210), Word("Văn", 150, 210), Word("Một", 110, 240),
            Word("001200000001", 310, 210),
        };
        var page = new PageScan(1, words, ColumnLines: [100, 300, 500], RowLines: [100, 200, 300]);

        var table = _builder.Build(page, "p.1");

        Assert.Equal(3, table.Rows.Count);
        Assert.Equal(["DANH SÁCH"], table.Rows[0]);
        Assert.Equal(["Họ tên", "CCCD"], table.Rows[1]);
        Assert.Equal(["Trần Văn Một", "001200000001"], table.Rows[2]);
    }

    [Fact]
    public void Build_splits_lines_on_wide_gaps_when_no_grid_is_found()
    {
        var words = new List<OcrWord> { Word("Họ", 10, 10), Word("tên", 40, 10), Word("CCCD", 300, 10) };
        var page = new PageScan(1, words, ColumnLines: [], RowLines: []);

        var table = _builder.Build(page, "p.1");

        Assert.Equal(["Họ tên", "CCCD"], Assert.Single(table.Rows));
    }

    private static OcrWord Word(string text, double x, double y) => new(text, x, y, x + text.Length * 8, y + 20);
}
