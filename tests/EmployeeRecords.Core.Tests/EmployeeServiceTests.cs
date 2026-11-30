using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Services;
using EmployeeRecords.Core.Storage;

namespace EmployeeRecords.Core.Tests;

public class EmployeeServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private readonly FakeRepository _repository = new();
    private readonly EmployeeService _service;

    public EmployeeServiceTests() => _service = new EmployeeService(_repository, new FixedClock(Now));

    [Fact]
    public async Task SaveAsync_skips_nameless_rows_and_reports_duplicates()
    {
        var records = new[] { Record("Trần Văn Một"), Record("Trần Văn Một"), Record("  ") };

        var result = await _service.SaveAsync(records);

        Assert.Equal(new SaveResult(Added: 1, Duplicates: 1, Skipped: 1), result);
        var stored = Assert.Single(_repository.Stored);
        Assert.Equal(Now, stored.Record.ImportedAt);
        Assert.Equal(64, stored.DedupeKey.Length);
    }

    [Fact]
    public async Task SaveAsync_builds_accent_free_search_text()
    {
        await _service.SaveAsync([Record("Đặng Thị Ngọc")]);

        Assert.Contains("dang thi ngoc", _repository.Stored[0].SearchText);
        Assert.Contains("001200000001", _repository.Stored[0].SearchText);
        Assert.Contains("cong nhan", _repository.Stored[0].SearchText);
    }

    [Fact]
    public async Task SearchAsync_caps_page_size_and_converts_page_to_offset()
    {
        await _service.SearchAsync("Ngọc", page: 3, pageSize: 5000);

        var (terms, offset, limit) = _repository.LastSearch;
        Assert.Equal(["ngoc"], terms);
        Assert.Equal(200, offset);
        Assert.Equal(EmployeeService.MaxPageSize, limit);
    }

    [Fact]
    public void BuildDedupeKey_ignores_accent_and_case_differences()
    {
        var accented = Record("Trần Văn Một");
        var plain = Record("tran van mot");

        Assert.Equal(EmployeeService.BuildDedupeKey(accented), EmployeeService.BuildDedupeKey(plain));
    }

    private static EmployeeRecord Record(string name) => new()
    {
        FullName = name,
        CitizenId = "001200000001",
        Position = "Công nhân",
        DocumentTitle = "DANH SÁCH MẪU",
        Details = [new RecordField("Số tiền", "100,000")],
    };

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeRepository : IEmployeeRepository
    {
        public List<EmployeeRecordInsert> Stored { get; } = [];
        public (IReadOnlyList<string> Terms, int Offset, int Limit) LastSearch { get; private set; }

        public Task<PagedResult<EmployeeRecord>> SearchAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken)
        {
            LastSearch = (terms, offset, limit);
            return Task.FromResult(new PagedResult<EmployeeRecord>([], 0));
        }

        public Task<int> InsertNewAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken)
        {
            var added = 0;
            foreach (var record in records.Where(r => Stored.All(s => s.DedupeKey != r.DedupeKey)))
            {
                Stored.Add(record);
                added++;
            }
            return Task.FromResult(added);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
