using EmployeeRecords.Core.Models;

namespace EmployeeRecords.Core.Parsing;

public interface ITableRecordParser
{
    IReadOnlyList<EmployeeRecord> Parse(SourceTable table, string sourceFile);
}
