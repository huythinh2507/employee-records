using Microsoft.JSInterop;

namespace EmployeeRecords.Web.Interop;

public interface IFileSaver
{
    Task SaveTextAsync(string fileName, string content, string contentType);
}

public sealed class FileSaver(IJSRuntime js) : IFileSaver
{
    public async Task SaveTextAsync(string fileName, string content, string contentType)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/download.js");
        await module.InvokeVoidAsync("saveText", fileName, content, contentType);
    }
}
