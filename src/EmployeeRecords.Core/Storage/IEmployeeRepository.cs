using EmployeeRecords.Core.Models;

namespace EmployeeRecords.Core.Storage;

public sealed record EmployeeRecordInsert(EmployeeRecord Record, string SearchText, string DedupeKey);

public interface IEmployeeRepository
{
    Task<PagedResult<EmployeeRecord>> SearchAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken);

    Task<PagedResult<EmployeeSummary>> SearchPeopleAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<EmployeeRecord>> GetByPersonAsync(string personKey, int limit, CancellationToken cancellationToken);

    Task<int> InsertNewAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken);

    Task UpdateAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
