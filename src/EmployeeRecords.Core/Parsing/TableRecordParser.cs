using System.Text.RegularExpressions;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;

namespace EmployeeRecords.Core.Parsing;

public sealed partial class TableRecordParser : ITableRecordParser
{
    private const int MaxTitleParts = 3;

    private static readonly string[] NameHeaders = ["ho va ten", "ho ten", "ten nhan vien", "ten nv", "full name", "employee name", "name", "ten"];
    private static readonly string[] IdHeaders = ["cccd", "cmnd", "can cuoc", "citizen id", "national id", "id number"];
    private static readonly string[] CodeHeaders = ["mnv", "ma nv", "ma nhan vien", "employee code"];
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
        var expectSubHeader = false;

        foreach (var row in table.Rows)
        {
            var filled = row.Where(c => !string.IsNullOrWhiteSpace(c)).Select(CellText.Clean).ToList();
            if (filled.Count == 0)
                continue;

            var header = ColumnMap.TryCreate(row);
            if (header is not null)
            {
                columns = header;
                expectSubHeader = true;
                documentTitle = titleParts.Count > 0 ? string.Join(" - ", titleParts) : table.Name;
                titleParts.Clear();
                collectingTitle = false;
                continue;
            }

            if (expectSubHeader)
            {
                expectSubHeader = false;
                if (columns!.TryApplySubHeader(row))
                    continue;
            }

            var folded = TextFolding.Fold(string.Join(' ', filled));
            if (filled.Count <= 2 && (folded.Contains("danh sach") || folded.StartsWith("bang ")))
            {
                titleParts = [string.Join(' ', filled)];
                collectingTitle = true;
                columns = null;
                continue;
            }

            if (columns is null)
            {
                if (collectingTitle && titleParts.Count < MaxTitleParts)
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
        private int _code = -1;
        private int _sequence = -1;
        private readonly List<int> _positions = [];
        private readonly List<(int Index, string Label)> _details = [];
        private string[] _labels = [];

        public static ColumnMap? TryCreate(IReadOnlyList<string> row)
        {
            var map = new ColumnMap { _labels = row.Select(CellText.Clean).ToArray() };
            for (var i = 0; i < row.Count; i++)
            {
                var label = map._labels[i];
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
                else if (map._code < 0 && Matches(folded, CodeHeaders))
                    map._code = i;
                else if (Matches(folded, PositionHeaders))
                    map._positions.Add(i);
                else
                    map._details.Add((i, label));
            }

            var isHeader = map._name >= 0 && (map._id >= 0 || map._code >= 0 || map._positions.Count > 0);
            return isHeader ? map : null;
        }

        // Grouped headers put column labels on the next row, e.g. "Khấu trừ" over "BHXH (8%)".
        public bool TryApplySubHeader(IReadOnlyList<string> row)
        {
            var subLabels = row.Select(CellText.Clean).ToArray();
            var filled = Enumerable.Range(0, subLabels.Length).Where(i => subLabels[i].Length > 0).ToList();
            var isSubHeader = Cell(row, _name).Length == 0
                && filled.Count > 0
                && filled.All(i => !IsKeyColumn(i) && (subLabels[i].Any(char.IsLetter) || GroupLabel(i, subLabels) is not null));
            if (!isSubHeader)
                return false;

            foreach (var i in filled)
            {
                var label = GroupLabel(i, subLabels) is { } group && TextFolding.Fold(group) != TextFolding.Fold(subLabels[i])
                    ? $"{group} {subLabels[i]}"
                    : subLabels[i];
                _details.RemoveAll(d => d.Index == i);
                _details.Add((i, label));
            }
            _details.Sort((a, b) => a.Index.CompareTo(b.Index));
            return true;
        }

        private string? GroupLabel(int index, string[] subLabels)
        {
            for (var i = index; i >= 0; i--)
            {
                if (i >= subLabels.Length || subLabels[i].Length == 0)
                    return null;
                if (i < _labels.Length && _labels[i].Length > 0)
                    return _labels[i];
            }
            return null;
        }

        private bool IsKeyColumn(int index) =>
            index == _name || index == _id || index == _code || index == _sequence || _positions.Contains(index);

        public EmployeeRecord? ToRecord(IReadOnlyList<string> row)
        {
            var name = TrimLeadingNumber(Cell(row, _name));
            if (name.Length == 0 || !name.Any(char.IsLetter))
                return null;

            var id = NormalizeId(Cell(row, _id));
            var hasSequence = CellText.Digits(Cell(row, _sequence)).Length > 0;
            var position = _positions.Select(i => Cell(row, i)).MaxBy(v => v.Length) ?? "";
            var mappedCount = _details.Count + (_id >= 0 ? 1 : 0) + (_positions.Count > 0 ? 1 : 0);
            var filledCount = _details.Count(d => Cell(row, d.Index).Length > 0)
                + (Cell(row, _id).Length > 0 ? 1 : 0)
                + (position.Length > 0 ? 1 : 0);
            if (id.Length < 6 && !hasSequence && filledCount * 2 < mappedCount)
                return null;

            return new EmployeeRecord
            {
                FullName = name,
                CitizenId = id.Length >= 6 ? id : Cell(row, _id),
                EmployeeCode = Cell(row, _code),
                Position = position,
                Details = _details
                    .Select(d => new RecordField(d.Label, Cell(row, d.Index)))
                    .Where(f => f.Value.Length > 0)
                    .ToList(),
            };
        }

        private static bool Matches(string folded, string[] keywords)
        {
            // OCR scatters stray marks between header words, so single characters are ignored.
            var parts = HeaderSeparators().Split(folded);
            var words = parts.Where(w => w.Length > 1 || w == "#").ToArray();
            var compact = string.Concat(words);
            // Spreadsheets stack short headers letter by letter, e.g. "S\nT\nT".
            var stacked = string.Concat(parts);
            return keywords.Any(k => k.Contains(' ') ? compact.Contains(k.Replace(" ", "")) : words.Contains(k) || stacked == k);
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
