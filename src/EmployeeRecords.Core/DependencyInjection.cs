using EmployeeRecords.Core.Parsing;
using EmployeeRecords.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeRecords.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddEmployeeRecordsCore(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPageTableBuilder, PageTableBuilder>();
        services.AddSingleton<ITableRecordParser, TableRecordParser>();
        services.AddSingleton<ISpreadsheetReader, SpreadsheetReader>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        return services;
    }
}
