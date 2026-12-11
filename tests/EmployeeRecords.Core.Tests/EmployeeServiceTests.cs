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
    public async Task SearchPeopleAsync_folds_query_and_caps_page_size()
    {
        await _service.SearchPeopleAsync("Đặng  Ngọc", page: 2, pageSize: 0);

        var (terms, offset, limit) = _repository.LastPeopleSearch;
        Assert.Equal(["dang", "ngoc"], terms);
        Assert.Equal(1, offset);
        Assert.Equal(1, limit);
    }

    [Fact]
    public async Task GetPersonRecordsAsync_caps_the_number_of_records()
    {
        await _service.GetPersonRecordsAsync("mnv:112");

        Assert.Equal(("mnv:112", EmployeeService.MaxPersonRecords), _repository.LastPersonLoad);
    }

    [Fact]
    public async Task SaveAsync_keeps_employee_code_in_search_text_and_dedupe_key()
    {
        var withCode = Record("Trần Văn Một");
        withCode.EmployeeCode = "112";

        await _service.SaveAsync([withCode, Record("Trần Văn Một")]);

        Assert.Equal(2, _repository.Stored.Count);
        Assert.Contains("112", _repository.Stored[0].SearchText);
    }

    [Theory]
    [InlineData("112", "", 2, true)]
    [InlineData("", "001200000001", 2, true)]
    [InlineData("112", "", 1, false)]
    [InlineData("", "", 2, false)]
    public void EmployeeSummary_flags_duplicate_id_only_when_an_id_has_several_names(string code, string citizenId, int nameCount, bool expected)
    {
        var person = new EmployeeSummary("key", code, citizenId, "Trần Văn Một", "", nameCount, []);

        Assert.Equal(expected, person.HasDuplicateId);
    }

    [Fact]
    public async Task UpdateAsync_keeps_id_and_import_time_and_recomputes_keys()
    {
        var record = Record("Trần Văn Một");
        record.ImportedAt = Now;
        var before = EmployeeService.BuildDedupeKey(record);
        record.FullName = "  Trần Văn Hai ";

        await _service.UpdateAsync([record]);

        var updated = Assert.Single(_repository.Updated);
        Assert.Equal(record.Id, updated.Record.Id);
        Assert.Equal(Now, updated.Record.ImportedAt);
        Assert.Equal("Trần Văn Hai", updated.Record.FullName);
        Assert.Contains("tran van hai", updated.SearchText);
        Assert.NotEqual(before, updated.DedupeKey);
    }

    [Fact]
    public async Task UpdateAsync_rejects_a_record_without_a_name()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync([Record(" ")]));
        Assert.Empty(_repository.Updated);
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

        public (IReadOnlyList<string> Terms, int Offset, int Limit) LastPeopleSearch { get; private set; }

        public Task<PagedResult<EmployeeSummary>> SearchPeopleAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken)
        {
            LastPeopleSearch = (terms, offset, limit);
            return Task.FromResult(new PagedResult<EmployeeSummary>([], 0));
        }

        public (string PersonKey, int Limit) LastPersonLoad { get; private set; }

        public Task<IReadOnlyList<EmployeeRecord>> GetByPersonAsync(string personKey, int limit, CancellationToken cancellationToken)
        {
            LastPersonLoad = (personKey, limit);
            return Task.FromResult<IReadOnlyList<EmployeeRecord>>([]);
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

        public List<EmployeeRecordInsert> Updated { get; } = [];

        public Task UpdateAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken)
        {
            Updated.AddRange(records);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
