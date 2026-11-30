using EmployeeRecords.Core.Parsing;
using Microsoft.JSInterop;

namespace EmployeeRecords.Web.Interop;

public interface IPdfScanner
{
    Task<IReadOnlyList<PageScan>> ScanAsync(byte[] pdf, IProgress<string> progress, CancellationToken cancellationToken);
}

public sealed class PdfScanner(IJSRuntime js) : IPdfScanner, IAsyncDisposable
{
    private IJSObjectReference? _module;

    public async Task<IReadOnlyList<PageScan>> ScanAsync(byte[] pdf, IProgress<string> progress, CancellationToken cancellationToken)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", cancellationToken, "./js/pdfScanner.js");
        using var relay = DotNetObjectReference.Create(new ProgressRelay(progress));
        return await _module.InvokeAsync<List<PageScan>>("scanPdf", cancellationToken, pdf, relay);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
            await _module.DisposeAsync();
    }

    public sealed class ProgressRelay(IProgress<string> progress)
    {
        [JSInvokable]
        public void Report(string message) => progress.Report(message);
    }
}
