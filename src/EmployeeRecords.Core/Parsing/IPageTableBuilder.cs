namespace EmployeeRecords.Core.Parsing;

public interface IPageTableBuilder
{
    SourceTable Build(PageScan page, string name);
}
