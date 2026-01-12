using Core.Models;

namespace Core.Reporting;

public interface IReportGenerator
{
    Task GenerateReportAsync(
        string companyName,
        Dictionary<string, DomainResult> analysisResults,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate,
        string language = "en");
}
