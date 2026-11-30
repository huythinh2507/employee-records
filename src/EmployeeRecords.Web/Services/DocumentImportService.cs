using EmployeeRecords.Core.Models;
using EmployeeRecords.Core.Parsing;
using EmployeeRecords.Web.Interop;
using Microsoft.AspNetCore.Components.Forms;

namespace EmployeeRecords.Web.Services;

public sealed record ImportPreview(string FileName, IReadOnlyList<EmployeeRecord> Records);

public sealed class UnsupportedFileException(string message) : Exception(message);

public interface IDocumentImportService
{
    string AcceptAttribute { get; }

    Task<ImportPreview> ReadAsync(IBrowserFile file, IProgress<string> progress, CancellationToken cancellationToken);
}

public sealed class DocumentImportService(
    IPdfScanner pdfScanner,
    IPageTableBuilder pageTableBuilder,
    ISpreadsheetReader spreadsheetReader,
    ITableRecordParser recordParser) : IDocumentImportService
{
    private const long MaxFileBytes = 25 * 1024 * 1024;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] OleSignature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    public string AcceptAttribute => ".pdf,.xlsx,.xls,.csv";

    public async Task<ImportPreview> ReadAsync(IBrowserFile file, IProgress<string> progress, CancellationToken cancellationToken)
    {
        if (file.Size > MaxFileBytes)
            throw new UnsupportedFileException($"{file.Name} is larger than 25 MB.");

        var extension = Path.GetExtension(file.Name).ToLowerInvariant();
        progress.Report($"Loading {file.Name}");
        var bytes = await ReadAllBytesAsync(file, cancellationToken);

        var records = extension switch
        {
            ".pdf" when bytes.AsSpan().StartsWith(PdfSignature) => await ReadPdfAsync(bytes, file.Name, progress, cancellationToken),
            ".xlsx" when bytes.AsSpan().StartsWith(ZipSignature) => ReadSpreadsheet(bytes, file.Name),
            ".xls" when bytes.AsSpan().StartsWith(OleSignature) => ReadSpreadsheet(bytes, file.Name),
            ".csv" when !bytes.AsSpan().Contains((byte)0) => ReadSpreadsheet(bytes, file.Name),
            ".pdf" or ".xlsx" or ".xls" or ".csv" => throw new UnsupportedFileException($"{file.Name} does not look like a real {extension} file."),
            _ => throw new UnsupportedFileException($"{file.Name}: only PDF, Excel (.xlsx, .xls) and CSV files are supported."),
        };

        return new ImportPreview(file.Name, records);
    }

    private async Task<IReadOnlyList<EmployeeRecord>> ReadPdfAsync(byte[] bytes, string fileName, IProgress<string> progress, CancellationToken cancellationToken)
    {
        var pages = await pdfScanner.ScanAsync(bytes, progress, cancellationToken);
        var rows = pages
            .OrderBy(p => p.PageNumber)
            .SelectMany(p => pageTableBuilder.Build(p, $"{fileName} p.{p.PageNumber}").Rows)
            .ToList();
        return recordParser.Parse(new SourceTable(fileName, rows), fileName);
    }

    private IReadOnlyList<EmployeeRecord> ReadSpreadsheet(byte[] bytes, string fileName)
    {
        using var stream = new MemoryStream(bytes);
        return spreadsheetReader.Read(stream, fileName)
            .SelectMany(table => recordParser.Parse(table, fileName))
            .ToList();
    }

    private static async Task<byte[]> ReadAllBytesAsync(IBrowserFile file, CancellationToken cancellationToken)
    {
        await using var source = file.OpenReadStream(MaxFileBytes, cancellationToken);
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}
