namespace EmployeeRecords.Core.Models;

public sealed record EmployeeSummary(
    string PersonKey,
    string EmployeeCode,
    string CitizenId,
    string FullName,
    string Position,
    int NameCount,
    IReadOnlyList<string> Names)
{
    public bool HasDuplicateId => (EmployeeCode.Length > 0 || CitizenId.Length > 0) && NameCount > 1;
}
