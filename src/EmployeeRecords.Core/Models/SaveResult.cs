namespace EmployeeRecords.Core.Models;

public sealed record SaveResult(int Added, int Duplicates, int Skipped);
