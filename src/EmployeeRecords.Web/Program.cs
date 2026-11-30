using EmployeeRecords.Core;
using EmployeeRecords.Core.Storage;
using EmployeeRecords.Web;
using EmployeeRecords.Web.Configuration;
using EmployeeRecords.Web.Interop;
using EmployeeRecords.Web.Services;
using EmployeeRecords.Web.Storage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var supabase = SupabaseOptions.Load(builder.Configuration);

builder.Services.AddEmployeeRecordsCore();
builder.Services.AddScoped<IEmployeeRepository>(_ => new SupabaseEmployeeRepository(new HttpClient
{
    BaseAddress = new Uri(supabase.Url.TrimEnd('/') + "/rest/v1/"),
    DefaultRequestHeaders = { { "apikey", supabase.PublishableKey } },
}));
builder.Services.AddScoped<IPdfScanner, PdfScanner>();
builder.Services.AddScoped<IFileSaver, FileSaver>();
builder.Services.AddScoped<IDocumentImportService, DocumentImportService>();

await builder.Build().RunAsync();
