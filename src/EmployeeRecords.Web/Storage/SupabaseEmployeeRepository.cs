using System.Net.Http.Json;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Storage;

namespace EmployeeRecords.Web.Storage;

public sealed class SupabaseEmployeeRepository(HttpClient http) : IEmployeeRepository
{
    private const string Table = "employee_records";
    private const string Columns = "id,full_name,citizen_id,employee_code,position,document_title,source_file,details,imported_at";
    private const string PeopleView = "employee_people";
    private const string PeopleColumns = "person_key,employee_code,citizen_id,full_name,position,name_count,names";
    private const string PersonRecordsView = "employee_record_people";

    public async Task<PagedResult<EmployeeRecord>> SearchAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken)
    {
        var order = terms.Count > 0 ? "full_name.asc,id.asc" : "imported_at.desc,id.asc";
        var url = $"{Table}?select={Columns}&order={order}&offset={offset}&limit={limit}" + SearchFilter(terms);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Prefer", "count=exact");
        using var response = await SendAsync(request, "Search", cancellationToken);

        var rows = await response.Content.ReadFromJsonAsync(SupabaseJsonContext.Default.ListEmployeeRow, cancellationToken) ?? [];
        var total = ParseTotal(response) ?? offset + rows.Count;
        return new PagedResult<EmployeeRecord>(rows.Select(EmployeeRowMapping.ToRecord).ToList(), total);
    }

    public async Task<PagedResult<EmployeeSummary>> SearchPeopleAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken)
    {
        var url = $"{PeopleView}?select={PeopleColumns}&order=full_name.asc,person_key.asc&offset={offset}&limit={limit}" + SearchFilter(terms);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Prefer", "count=exact");
        using var response = await SendAsync(request, "Search", cancellationToken);

        var rows = await response.Content.ReadFromJsonAsync(SupabaseJsonContext.Default.ListPersonRow, cancellationToken) ?? [];
        var total = ParseTotal(response) ?? offset + rows.Count;
        return new PagedResult<EmployeeSummary>(rows.Select(EmployeeRowMapping.ToSummary).ToList(), total);
    }

    public async Task<IReadOnlyList<EmployeeRecord>> GetByPersonAsync(string personKey, int limit, CancellationToken cancellationToken)
    {
        var url = $"{PersonRecordsView}?select={Columns}&person_key=eq.{Uri.EscapeDataString(personKey)}&order=imported_at.desc,id.desc&limit={limit}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await SendAsync(request, "Load", cancellationToken);

        var rows = await response.Content.ReadFromJsonAsync(SupabaseJsonContext.Default.ListEmployeeRow, cancellationToken) ?? [];
        return rows.Select(EmployeeRowMapping.ToRecord).ToList();
    }

    public async Task<int> InsertNewAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken)
    {
        if (records.Count == 0)
            return 0;

        var body = records.Select(EmployeeRowMapping.ToInsertRow).ToList();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Table}?on_conflict=dedupe_key&select=id")
        {
            Content = JsonContent.Create(body, SupabaseJsonContext.Default.ListEmployeeInsertRow),
        };
        request.Headers.Add("Prefer", "return=representation,resolution=ignore-duplicates");
        using var response = await SendAsync(request, "Save", cancellationToken);

        var inserted = await response.Content.ReadFromJsonAsync(SupabaseJsonContext.Default.ListInsertedRow, cancellationToken) ?? [];
        return inserted.Count;
    }

    public async Task UpdateAsync(IReadOnlyList<EmployeeRecordInsert> records, CancellationToken cancellationToken)
    {
        if (records.Count == 0)
            return;

        var body = records.Select(EmployeeRowMapping.ToUpdateRow).ToList();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Table}?on_conflict=id")
        {
            Content = JsonContent.Create(body, SupabaseJsonContext.Default.ListEmployeeInsertRow),
        };
        request.Headers.Add("Prefer", "return=minimal,resolution=merge-duplicates");
        using var response = await SendAsync(request, "Update", cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"{Table}?id=eq.{id}");
        using var response = await SendAsync(request, "Delete", cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string operation, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new EmployeeStorageException($"{operation} failed: the database could not be reached.", ex);
        }

        if (response.IsSuccessStatusCode)
            return response;

        var status = (int)response.StatusCode;
        response.Dispose();
        throw new EmployeeStorageException(status switch
        {
            409 => $"{operation} failed: another record already holds exactly the same data.",
            401 or 403 => $"{operation} failed: the database does not allow this yet. Check every migration has been run.",
            _ => $"{operation} failed (HTTP {status}).",
        });
    }

    private static string SearchFilter(IReadOnlyList<string> terms) =>
        terms.Count == 0
            ? ""
            : "&and=(" + string.Join(',', terms.Select(t => $"search_text.ilike.*{Uri.EscapeDataString(t)}*")) + ")";

    private static int? ParseTotal(HttpResponseMessage response)
    {
        if (!response.Content.Headers.TryGetValues("Content-Range", out var values))
            return null;
        var range = values.FirstOrDefault() ?? "";
        var slash = range.LastIndexOf('/');
        return slash >= 0 && int.TryParse(range[(slash + 1)..], out var total) ? total : null;
    }
}
