using System.Text.Json.Serialization;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Storage;

namespace EmployeeRecords.Web.Storage;

internal sealed class EmployeeRow
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("full_name")] public string FullName { get; set; } = "";
    [JsonPropertyName("citizen_id")] public string CitizenId { get; set; } = "";
    [JsonPropertyName("employee_code")] public string EmployeeCode { get; set; } = "";
    [JsonPropertyName("position")] public string Position { get; set; } = "";
    [JsonPropertyName("document_title")] public string DocumentTitle { get; set; } = "";
    [JsonPropertyName("source_file")] public string SourceFile { get; set; } = "";
    [JsonPropertyName("details")] public List<DetailRow> Details { get; set; } = [];
    [JsonPropertyName("imported_at")] public DateTimeOffset ImportedAt { get; set; }
}

internal sealed class EmployeeInsertRow
{
    [JsonPropertyName("id"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Guid? Id { get; set; }
    [JsonPropertyName("full_name")] public string FullName { get; set; } = "";
    [JsonPropertyName("citizen_id")] public string CitizenId { get; set; } = "";
    [JsonPropertyName("employee_code")] public string EmployeeCode { get; set; } = "";
    [JsonPropertyName("position")] public string Position { get; set; } = "";
    [JsonPropertyName("document_title")] public string DocumentTitle { get; set; } = "";
    [JsonPropertyName("source_file")] public string SourceFile { get; set; } = "";
    [JsonPropertyName("details")] public List<DetailRow> Details { get; set; } = [];
    [JsonPropertyName("search_text")] public string SearchText { get; set; } = "";
    [JsonPropertyName("dedupe_key")] public string DedupeKey { get; set; } = "";
    [JsonPropertyName("imported_at")] public DateTimeOffset ImportedAt { get; set; }
}

internal sealed class DetailRow
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("value")] public string Value { get; set; } = "";
}

internal sealed class InsertedRow
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
}

internal sealed class PersonRow
{
    [JsonPropertyName("person_key")] public string PersonKey { get; set; } = "";
    [JsonPropertyName("employee_code")] public string EmployeeCode { get; set; } = "";
    [JsonPropertyName("citizen_id")] public string CitizenId { get; set; } = "";
    [JsonPropertyName("full_name")] public string FullName { get; set; } = "";
    [JsonPropertyName("position")] public string Position { get; set; } = "";
    [JsonPropertyName("name_count")] public int NameCount { get; set; }
    [JsonPropertyName("names")] public List<string> Names { get; set; } = [];
}

[JsonSerializable(typeof(List<EmployeeRow>))]
[JsonSerializable(typeof(List<PersonRow>))]
[JsonSerializable(typeof(List<EmployeeInsertRow>))]
[JsonSerializable(typeof(List<InsertedRow>))]
internal sealed partial class SupabaseJsonContext : JsonSerializerContext;

internal static class EmployeeRowMapping
{
    public static EmployeeRecord ToRecord(EmployeeRow row) => new()
    {
        Id = row.Id,
        FullName = row.FullName,
        CitizenId = row.CitizenId,
        EmployeeCode = row.EmployeeCode,
        Position = row.Position,
        DocumentTitle = row.DocumentTitle,
        SourceFile = row.SourceFile,
        ImportedAt = row.ImportedAt,
        Details = row.Details.Select(d => new RecordField(d.Label, d.Value)).ToList(),
    };

    public static EmployeeSummary ToSummary(PersonRow row) =>
        new(row.PersonKey, row.EmployeeCode, row.CitizenId, row.FullName, row.Position, row.NameCount, row.Names);

    public static EmployeeInsertRow ToUpdateRow(EmployeeRecordInsert update)
    {
        var row = ToInsertRow(update);
        row.Id = update.Record.Id;
        return row;
    }

    public static EmployeeInsertRow ToInsertRow(EmployeeRecordInsert insert) => new()
    {
        FullName = insert.Record.FullName,
        CitizenId = insert.Record.CitizenId,
        EmployeeCode = insert.Record.EmployeeCode,
        Position = insert.Record.Position,
        DocumentTitle = insert.Record.DocumentTitle,
        SourceFile = insert.Record.SourceFile,
        ImportedAt = insert.Record.ImportedAt,
        Details = insert.Record.Details.Select(d => new DetailRow { Label = d.Label, Value = d.Value }).ToList(),
        SearchText = insert.SearchText,
        DedupeKey = insert.DedupeKey,
    };
}
