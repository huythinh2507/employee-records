namespace EmployeeRecords.Core.Parsing;

public interface ISpreadsheetReader
{
    IReadOnlyList<SourceTable> Read(Stream stream, string fileName);
}
