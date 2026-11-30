namespace EmployeeRecords.Core.Parsing;

public sealed record SourceTable(string Name, IReadOnlyList<IReadOnlyList<string>> Rows);
