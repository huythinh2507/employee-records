using EmployeeRecords.Core.Models;

namespace EmployeeRecords.Core.Services;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeRecord>> SearchAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<PagedResult<EmployeeSummary>> SearchPeopleAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeRecord>> GetPersonRecordsAsync(string personKey, CancellationToken cancellationToken = default);

    Task<SaveResult> SaveAsync(IReadOnlyList<EmployeeRecord> records, CancellationToken cancellationToken = default);

    Task UpdateAsync(IReadOnlyList<EmployeeRecord> records, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<string> ExportJsonAsync(CancellationToken cancellationToken = default);
}
