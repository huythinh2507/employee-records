namespace EmployeeRecords.Core.Parsing;

public sealed record OcrWord(string Text, double X0, double Y0, double X1, double Y1)
{
    public double CenterX => (X0 + X1) / 2;
    public double CenterY => (Y0 + Y1) / 2;
    public double Height => Y1 - Y0;
}

public sealed record PageScan(
    int PageNumber,
    IReadOnlyList<OcrWord> Words,
    IReadOnlyList<double> ColumnLines,
    IReadOnlyList<double> RowLines);
