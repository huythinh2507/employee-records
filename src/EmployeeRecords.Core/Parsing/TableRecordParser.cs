using System.Text.RegularExpressions;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Parsing;

public sealed partial class TableRecordParser : ITableRecordParser
{
    private const int MaxTitleParts = 3;

    private static readonly string[] NameHeaders = ["ho va ten", "ho ten", "ten nhan vien", "ten nv", "full name", "employee name", "name", "ten"];
    private static readonly string[] IdHeaders = ["cccd", "cmnd", "can cuoc", "citizen id", "national id", "id number"];
    private static readonly string[] PositionHeaders = ["chuc vu", "chuc danh", "vi tri", "position", "job title"];
    private static readonly string[] IgnoredHeaders = ["stt", "no", "#", "ky nhan", "ky ten", "signature"];
    private static readonly string[] TotalMarkers = ["tong cong", "tong so", "total", "cong:"];

    public IReadOnlyList<EmployeeRecord> Parse(SourceTable table, string sourceFile)
    {
        var records = new List<EmployeeRecord>();
        var titleParts = new List<string>();
        var collectingTitle = false;
        var documentTitle = "";
        ColumnMap? columns = null;

        foreach (var row in table.Rows)
        {
            var filled = row.Where(c => !string.IsNullOrWhiteSpace(c)).Select(CellText.Clean).ToList();
            if (filled.Count == 0)
                continue;

            var header = ColumnMap.TryCreate(row);
            if (header is not null)
            {
                columns = header;
                documentTitle = titleParts.Count > 0 ? string.Join(" - ", titleParts) : table.Name;
                titleParts.Clear();
                collectingTitle = false;
                continue;
            }

            var folded = TextFolding.Fold(string.Join(' ', filled));
            if (filled.Count <= 2 && folded.Contains("danh sach"))
            {
                titleParts = [string.Join(' ', filled)];
                collectingTitle = true;
                columns = null;
                continue;
            }

            if (columns is null)
            {
                if (collectingTitle && filled.Count == 1 && titleParts.Count < MaxTitleParts)
                    titleParts.Add(filled[0]);
                continue;
            }

            if (TotalMarkers.Any(folded.StartsWith))
            {
                columns = null;
                continue;
            }

            var record = columns.ToRecord(row);
            if (record is null)
                continue;

            record.DocumentTitle = documentTitle;
            record.SourceFile = sourceFile;
            records.Add(record);
        }

        return records;
    }

    private sealed class ColumnMap
    {
        private int _name = -1;
        private int _id = -1;
        private int _position = -1;
        private int _sequence = -1;
        private readonly List<(int Index, string Label)> _details = [];

        public static ColumnMap? TryCreate(IReadOnlyList<string> row)
        {
            var map = new ColumnMap();
            for (var i = 0; i < row.Count; i++)
            {
                var label = CellText.Clean(row[i]);
                var folded = TextFolding.Fold(label);
                if (folded.Length == 0)
                    continue;

                if (Matches(folded, IgnoredHeaders))
                {
                    if (folded is "stt" or "no" or "no." or "#")
                        map._sequence = i;
                }
                else if (map._name < 0 && Matches(folded, NameHeaders))
                    map._name = i;
                else if (map._id < 0 && Matches(folded, IdHeaders))
                    map._id = i;
                else if (map._position < 0 && Matches(folded, PositionHeaders))
                    map._position = i;
                else
                    map._details.Add((i, label));
            }

            var isHeader = map._name >= 0 && (map._id >= 0 || map._position >= 0);
            return isHeader ? map : null;
        }

        public EmployeeRecord? ToRecord(IReadOnlyList<string> row)
        {
            var name = TrimLeadingNumber(Cell(row, _name));
            if (name.Length == 0 || !name.Any(char.IsLetter))
                return null;

            var id = NormalizeId(Cell(row, _id));
            var hasSequence = CellText.Digits(Cell(row, _sequence)).Length > 0;
            var mappedCount = _details.Count + (_id >= 0 ? 1 : 0) + (_position >= 0 ? 1 : 0);
            var filledCount = _details.Count(d => Cell(row, d.Index).Length > 0)
                + (Cell(row, _id).Length > 0 ? 1 : 0)
                + (Cell(row, _position).Length > 0 ? 1 : 0);
            if (id.Length < 6 && !hasSequence && filledCount * 2 < mappedCount)
                return null;

            return new EmployeeRecord
            {
                FullName = name,
                CitizenId = id.Length >= 6 ? id : Cell(row, _id),
                Position = Cell(row, _position),
                Details = _details
                    .Select(d => new RecordField(d.Label, Cell(row, d.Index)))
                    .Where(f => f.Value.Length > 0)
                    .ToList(),
            };
        }

        private static bool Matches(string folded, string[] keywords)
        {
            // OCR scatters stray marks between header words, so single characters are ignored.
            var words = HeaderSeparators().Split(folded).Where(w => w.Length > 1 || w == "#").ToArray();
            var compact = string.Concat(words);
            return keywords.Any(k => k.Contains(' ') ? compact.Contains(k.Replace(" ", "")) : words.Contains(k));
        }

        private static string Cell(IReadOnlyList<string> row, int index) =>
            index >= 0 && index < row.Count ? CellText.Clean(row[index]) : "";

        private static string TrimLeadingNumber(string value) =>
            CellText.Clean(value.TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ' '));

        private static string NormalizeId(string value)
        {
            var digits = CellText.Digits(value);
            // Spreadsheets store CCCD as a number and drop the leading zero.
            return digits.Length == 11 ? "0" + digits : digits;
        }
    }

    [GeneratedRegex("[^a-z0-9#]+")]
    private static partial Regex HeaderSeparators();
}
