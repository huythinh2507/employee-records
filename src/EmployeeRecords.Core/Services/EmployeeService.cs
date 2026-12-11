using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Search;
using EmployeeRecords.Core.Storage;

namespace EmployeeRecords.Core.Services;

public sealed class EmployeeService(IEmployeeRepository repository, TimeProvider clock) : IEmployeeService
{
    public const int MaxPageSize = 100;
    public const int MaxPersonRecords = 120;
    private const int ExportPageSize = 1000;
    private const int InsertBatchSize = 500;

    public Task<PagedResult<EmployeeRecord>> SearchAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (offset, size) = PageWindow(page, pageSize);
        return repository.SearchAsync(SearchTerms.Parse(query), offset, size, cancellationToken);
    }

    public Task<PagedResult<EmployeeSummary>> SearchPeopleAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (offset, size) = PageWindow(page, pageSize);
        return repository.SearchPeopleAsync(SearchTerms.Parse(query), offset, size, cancellationToken);
    }

    public Task<IReadOnlyList<EmployeeRecord>> GetPersonRecordsAsync(string personKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(personKey);
        return repository.GetByPersonAsync(personKey, MaxPersonRecords, cancellationToken);
    }

    public async Task<SaveResult> SaveAsync(IReadOnlyList<EmployeeRecord> records, CancellationToken cancellationToken = default)
    {
        var importedAt = clock.GetUtcNow();
        var valid = records.Select(Sanitize).OfType<EmployeeRecord>().ToList();
        var inserts = valid
            .Select(r => { r.ImportedAt = importedAt; return new EmployeeRecordInsert(r, BuildSearchText(r), BuildDedupeKey(r)); })
            .ToList();

        var added = 0;
        foreach (var batch in inserts.Chunk(InsertBatchSize))
            added += await repository.InsertNewAsync(batch, cancellationToken);

        return new SaveResult(added, inserts.Count - added, records.Count - valid.Count);
    }

    public async Task UpdateAsync(IReadOnlyList<EmployeeRecord> records, CancellationToken cancellationToken = default)
    {
        var updates = records
            .Select(r => Sanitize(r) ?? throw new ArgumentException("Every record needs a name.", nameof(records)))
            .Select(r => new EmployeeRecordInsert(r, BuildSearchText(r), BuildDedupeKey(r)))
            .ToList();

        foreach (var batch in updates.Chunk(InsertBatchSize))
            await repository.UpdateAsync(batch, cancellationToken);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);

    public async Task<string> ExportJsonAsync(CancellationToken cancellationToken = default)
    {
        var all = new List<EmployeeRecord>();
        while (true)
        {
            var page = await repository.SearchAsync([], all.Count, ExportPageSize, cancellationToken);
            all.AddRange(page.Items);
            if (page.Items.Count < ExportPageSize)
                break;
        }
        return JsonSerializer.Serialize(all, EmployeeJsonContext.Default.ListEmployeeRecord);
    }

    public static string BuildSearchText(EmployeeRecord record)
    {
        var parts = new[] { record.FullName, record.CitizenId, record.EmployeeCode, record.Position, record.DocumentTitle, record.SourceFile }
            .Concat(record.Details.Select(d => d.Value));
        var text = TextFolding.Fold(string.Join(' ', parts));
        return text.Length > 8000 ? text[..8000] : text;
    }

    public static string BuildDedupeKey(EmployeeRecord record)
    {
        var parts = new[] { record.FullName, record.CitizenId, record.Position, record.DocumentTitle }
            .Concat(record.Details.Select(d => $"{d.Label}={d.Value}"))
            // Only when present, so records saved before MNV keep their keys.
            .Concat(record.EmployeeCode.Length > 0 ? [$"mnv={record.EmployeeCode}"] : [])
            .Select(TextFolding.Fold);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', parts)));
        return Convert.ToHexStringLower(hash);
    }

    private static EmployeeRecord? Sanitize(EmployeeRecord record)
    {
        var name = Limit(record.FullName, 200);
        if (name.Length == 0)
            return null;

        return new EmployeeRecord
        {
            Id = record.Id,
            ImportedAt = record.ImportedAt,
            FullName = name,
            CitizenId = Limit(record.CitizenId, 32),
            EmployeeCode = Limit(record.EmployeeCode, 32),
            Position = Limit(record.Position, 200),
            DocumentTitle = Limit(record.DocumentTitle, 500),
            SourceFile = Limit(record.SourceFile, 260),
            Details = record.Details
                .Select(d => new RecordField(Limit(d.Label, 200), Limit(d.Value, 1000)))
                .Where(d => d.Value.Length > 0)
                .Take(30)
                .ToList(),
        };
    }

    private static (int Offset, int Size) PageWindow(int page, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        return ((Math.Max(page, 1) - 1) * size, size);
    }

    private static string Limit(string? value, int max)
    {
        var trimmed = value?.Trim() ?? "";
        return trimmed.Length > max ? trimmed[..max] : trimmed;
    }
}
