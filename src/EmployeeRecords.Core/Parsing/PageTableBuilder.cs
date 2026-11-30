namespace EmployeeRecords.Core.Parsing;

public sealed class PageTableBuilder : IPageTableBuilder
{
    private const int MaxTitleLines = 8;

    public SourceTable Build(PageScan page, string name)
    {
        var hasGrid = page.ColumnLines.Count >= 3 && page.RowLines.Count >= 2;
        var rows = hasGrid ? BuildFromGrid(page) : BuildFromGaps(page.Words);
        return new SourceTable(name, rows);
    }

    private static List<IReadOnlyList<string>> BuildFromGrid(PageScan page)
    {
        var columns = page.ColumnLines.Order().ToArray();
        var rowLines = page.RowLines.Order().ToArray();
        var rows = new List<IReadOnlyList<string>>();

        var titleWords = page.Words.Where(w => w.CenterY < rowLines[0]).ToList();
        foreach (var line in GroupIntoLines(titleWords).TakeLast(MaxTitleLines))
            rows.Add([JoinLine(line)]);

        for (var r = 0; r < rowLines.Length - 1; r++)
        {
            var top = rowLines[r];
            var bottom = rowLines[r + 1];
            var bandWords = page.Words.Where(w => w.CenterY > top && w.CenterY < bottom).ToList();

            var cells = new string[columns.Length - 1];
            for (var c = 0; c < cells.Length; c++)
            {
                var left = columns[c];
                var right = columns[c + 1];
                var cellWords = bandWords.Where(w => w.CenterX > left && w.CenterX < right).ToList();
                cells[c] = CellText.Clean(string.Join(' ', GroupIntoLines(cellWords).Select(JoinLine)));
            }

            if (cells.Any(c => c.Length > 0))
                rows.Add(cells);
        }

        return rows;
    }

    private static List<IReadOnlyList<string>> BuildFromGaps(IReadOnlyList<OcrWord> words)
    {
        var rows = new List<IReadOnlyList<string>>();
        foreach (var line in GroupIntoLines(words))
        {
            var gapLimit = Median(line.Select(w => w.Height)) * 1.5;
            var cells = new List<string>();
            var current = new List<OcrWord> { line[0] };
            for (var i = 1; i < line.Count; i++)
            {
                if (line[i].X0 - line[i - 1].X1 > gapLimit)
                {
                    cells.Add(CellText.Clean(JoinLine(current)));
                    current = [];
                }
                current.Add(line[i]);
            }
            cells.Add(CellText.Clean(JoinLine(current)));
            rows.Add(cells);
        }
        return rows;
    }

    private static List<List<OcrWord>> GroupIntoLines(IEnumerable<OcrWord> words)
    {
        var lines = new List<List<OcrWord>>();
        foreach (var word in words.Where(w => !string.IsNullOrWhiteSpace(w.Text)).OrderBy(w => w.CenterY))
        {
            var line = lines.LastOrDefault();
            if (line is not null && Math.Abs(word.CenterY - line.Average(w => w.CenterY)) <= Math.Max(word.Height, line[0].Height) * 0.5)
                line.Add(word);
            else
                lines.Add([word]);
        }

        foreach (var line in lines)
            line.Sort((a, b) => a.X0.CompareTo(b.X0));
        return lines;
    }

    private static string JoinLine(IEnumerable<OcrWord> line) => string.Join(' ', line.Select(w => w.Text.Trim()));

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? 0 : sorted[sorted.Length / 2];
    }
}
