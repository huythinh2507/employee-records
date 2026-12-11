namespace EmployeeRecords.Core.Models;

public sealed class EmployeeRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = "";
    public string CitizenId { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public string Position { get; set; } = "";
    public string DocumentTitle { get; set; } = "";
    public string SourceFile { get; set; } = "";
    public DateTimeOffset ImportedAt { get; set; }
    public List<RecordField> Details { get; set; } = [];
}
