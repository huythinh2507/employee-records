using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Tests;

public class TextFoldingTests
{
    [Theory]
    [InlineData("Nguyễn Thị Bích Ngọc", "nguyen thi bich ngoc")]
    [InlineData("ĐẶNG VĂN ĐỨC", "dang van duc")]
    [InlineData("  Công   nhân\tsơ chế ", "cong nhan so che")]
    [InlineData("Nguyễn", "nguyen")]
    [InlineData(null, "")]
    public void Fold_removes_vietnamese_accents_and_extra_spaces(string? input, string expected)
    {
        Assert.Equal(expected, TextFolding.Fold(input));
    }

    [Fact]
    public void Parse_splits_query_into_safe_terms()
    {
        var terms = SearchTerms.Parse("Trần, 0790*(x) trần");

        Assert.Equal(["tran", "0790", "x"], terms);
    }

    [Fact]
    public void Parse_caps_the_number_of_terms()
    {
        var terms = SearchTerms.Parse("a b c d e f g h i j k");

        Assert.Equal(8, terms.Count);
    }
}
