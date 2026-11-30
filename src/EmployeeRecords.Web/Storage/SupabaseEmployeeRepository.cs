using System.Net.Http.Json;
using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Storage;

namespace EmployeeRecords.Web.Storage;

public sealed class SupabaseEmployeeRepository(HttpClient http) : IEmployeeRepository
{
    private const string Table = "employee_records";
    private const string Columns = "id,full_name,citizen_id,position,document_title,source_file,details,imported_at";

    public async Task<PagedResult<EmployeeRecord>> SearchAsync(IReadOnlyList<string> terms, int offset, int limit, CancellationToken cancellationToken)
    {
        var order = terms.Count > 0 ? "full_name.asc,id.asc" : "imported_at.desc,id.asc";
        var url = $"{Table}?select={Columns}&order={order}&offset={offset}&limit={limit}";
        if (terms.Count > 0)
            url += "&and=(" + string.Join(',', terms.Select(t => $"search_text.ilike.*{Uri.EscapeDataString(t)}*")) + ")";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Prefer", "count=exact");
        using var response = await SendAsync(request, "Search", cancellationToken);

        var rows = await response.Content.ReadFromJsonAsync(SupabaseJsonContext.Default.ListEmployeeRow, cancellationToken) ?? [];
        var total = ParseTotal(response) ?? offset + rows.Count;
        return new PagedResult<EmployeeRecord>(rows.Select(EmployeeRowMapping.ToRecord).ToList(), total);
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
        throw new EmployeeStorageException($"{operation} failed (HTTP {status}).");
    }

    private static int? ParseTotal(HttpResponseMessage response)
    {
        if (!response.Content.Headers.TryGetValues("Content-Range", out var values))
            return null;
        var range = values.FirstOrDefault() ?? "";
        var slash = range.LastIndexOf('/');
        return slash >= 0 && int.TryParse(range[(slash + 1)..], out var total) ? total : null;
    }
}
