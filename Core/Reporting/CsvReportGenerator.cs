using System.Text;
using Core.Models;
using Microsoft.Extensions.Logging;

namespace Core.Reporting;

public class CsvReportGenerator : IReportGenerator
{
    private readonly ILogger<CsvReportGenerator> _logger;

    public CsvReportGenerator(ILogger<CsvReportGenerator> logger)
    {
        _logger = logger;
    }

    public async Task GenerateReportAsync(
        string companyName,
        Dictionary<string, DomainResult> analysisResults,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate,
        string language = "en")
    {
        var baseDir = Path.GetDirectoryName(outputPath) ?? ".";
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        
        // Create CSV directory
        var csvDir = Path.Combine(baseDir, "csv");
        Directory.CreateDirectory(csvDir);

        // Generate summary CSV
        await GenerateSummaryCsvAsync(companyName, analysisResults, 
            Path.Combine(csvDir, $"summary_{timestamp}.csv"), startDate, endDate);

        // Generate narrative summary CSV
        await GenerateNarrativeSummaryCsvAsync(companyName, analysisResults,
            Path.Combine(csvDir, $"narrative_summary_{timestamp}.csv"), startDate, endDate, language);

        // Generate per-domain CSV files
        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;
            if (!data.Trends.Any()) continue;

            await GenerateDomainCsvAsync(companyName, domain, data,
                Path.Combine(csvDir, $"{domain}_{timestamp}.csv"), startDate, endDate);
        }

        // Generate correlations CSV if available
        if (analysisResults.TryGetValue("global_correlations", out var corrData))
        {
            await GenerateCorrelationsCsvAsync(companyName, corrData,
                Path.Combine(csvDir, $"correlations_{timestamp}.csv"), startDate, endDate);
        }

        _logger.LogInformation("CSV reports generated in {Dir}", csvDir);
    }

    private async Task GenerateSummaryCsvAsync(
        string companyName,
        Dictionary<string, DomainResult> analysisResults,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Company,Domain,Metric,Current,Min,Max,Avg,Trend,Slope,IsAnomaly,ChangePercent,StartDate,EndDate,GeneratedAt");

        // Data rows
        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;

            foreach (var (metric, result) in data.Trends)
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(companyName),
                    EscapeCsv(domain),
                    EscapeCsv(metric),
                    result.CurrentValue?.ToString("F2") ?? "",
                    result.MinValue?.ToString("F2") ?? "",
                    result.MaxValue?.ToString("F2") ?? "",
                    result.MeanValue?.ToString("F2") ?? "",
                    result.Direction.ToString(),
                    result.Slope?.ToString("F6") ?? "",
                    result.IsAnomaly.ToString(),
                    result.ChangePercentage?.ToString("P2") ?? "",
                    startDate?.ToString("yyyy-MM-dd") ?? "",
                    endDate?.ToString("yyyy-MM-dd") ?? "",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                ));
            }
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString());
        _logger.LogInformation("Summary CSV generated at {Path}", outputPath);
    }

    private async Task GenerateDomainCsvAsync(
        string companyName,
        string domain,
        DomainResult data,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Company,Metric,Current,Previous,Min,Max,Avg,Trend,Slope,ChangePercent,IsAnomaly,Description,StartDate,EndDate,GeneratedAt");

        // Data rows
        foreach (var (metric, result) in data.Trends)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(companyName),
                EscapeCsv(metric),
                result.CurrentValue?.ToString("F2") ?? "",
                result.PreviousValue?.ToString("F2") ?? "",
                result.MinValue?.ToString("F2") ?? "",
                result.MaxValue?.ToString("F2") ?? "",
                result.MeanValue?.ToString("F2") ?? "",
                result.Direction.ToString(),
                result.Slope?.ToString("F6") ?? "",
                result.ChangePercentage?.ToString("P2") ?? "",
                result.IsAnomaly.ToString(),
                EscapeCsv(result.Description ?? ""),
                startDate?.ToString("yyyy-MM-dd") ?? "",
                endDate?.ToString("yyyy-MM-dd") ?? "",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            ));
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString());
        _logger.LogDebug("Domain CSV generated: {Path}", outputPath);
    }

    private async Task GenerateCorrelationsCsvAsync(
        string companyName,
        DomainResult corrData,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Company,CorrelationDescription,StartDate,EndDate,GeneratedAt");

        // Extract correlations
        if (corrData.Insights.TryGetValue("correlations", out var corrs))
        {
            var correlationList = corrs as List<string>;
            if (correlationList?.Any() == true)
            {
                foreach (var correlation in correlationList)
                {
                    sb.AppendLine(string.Join(",",
                        EscapeCsv(companyName),
                        EscapeCsv(correlation),
                        startDate?.ToString("yyyy-MM-dd") ?? "",
                        endDate?.ToString("yyyy-MM-dd") ?? "",
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    ));
                }
            }
            else
            {
                // No correlations found
                sb.AppendLine(string.Join(",",
                    EscapeCsv(companyName),
                    "No correlations detected",
                    startDate?.ToString("yyyy-MM-dd") ?? "",
                    endDate?.ToString("yyyy-MM-dd") ?? "",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                ));
            }
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString());
        _logger.LogDebug("Correlations CSV generated: {Path}", outputPath);
    }

    private async Task GenerateNarrativeSummaryCsvAsync(
        string companyName,
        Dictionary<string, DomainResult> analysisResults,
        string outputPath,
        DateTime? startDate,
        DateTime? endDate,
        string language)
    {
        var translations = Translations.GetTranslations(language);
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Company,Domain,NarrativeSummary,StartDate,EndDate,GeneratedAt");

        // Generate narrative for each domain
        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;

            var trends = data.Trends;
            if (trends.Count == 0) continue;

            var narrative = GenerateDomainNarrative(domain, trends, translations);
            
            if (!string.IsNullOrEmpty(narrative))
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(companyName),
                    EscapeCsv(domain.ToUpperInvariant()),
                    EscapeCsv(narrative),
                    startDate?.ToString("yyyy-MM-dd") ?? "",
                    endDate?.ToString("yyyy-MM-dd") ?? "",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                ));
            }
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString());
        _logger.LogInformation("Narrative summary CSV generated at {Path}", outputPath);
    }

    private string GenerateDomainNarrative(
        string domain,
        Dictionary<string, TrendResult> trends,
        Dictionary<string, string> translations)
    {
        switch (domain)
        {
            case "security":
                var securityMetric = trends.FirstOrDefault(t => 
                    t.Key.Contains("total") || t.Key.Contains("alert") || t.Key.Contains("severity")).Value;
                
                if (securityMetric != null)
                {
                    var key = securityMetric.Direction switch
                    {
                        TrendDirection.Up => "sec_up",
                        TrendDirection.Down => "sec_down",
                        _ => "sec_stable"
                    };
                    return translations[key];
                }
                break;

            case "backup":
                var backupEntry = trends.FirstOrDefault(t => 
                    t.Key.Contains("success_rate") || t.Key.Contains("failed"));
                
                if (backupEntry.Value != null)
                {
                    var metricName = backupEntry.Key;
                    var backupMetric = backupEntry.Value;
                    
                    var successRate = metricName.Contains("success_rate") 
                        ? backupMetric.CurrentValue ?? 0.0
                        : 1.0 - ((backupMetric.CurrentValue ?? 0.0) / Math.Max(backupMetric.MaxValue ?? 1.0, 1.0));
                    
                    if (successRate < 1.0)
                    {
                        return string.Format(translations["backup_fail"], successRate * 100);
                    }
                    else if ((backupMetric.MinValue ?? 1.0) < 1.0)
                    {
                        return string.Format(translations["backup_past_fail"], (backupMetric.MinValue ?? 0.0) * 100);
                    }
                    else
                    {
                        return translations["backup_safe"];
                    }
                }
                break;

            case "advisor":
                var advisorMetric = trends.FirstOrDefault(t => 
                    t.Key.Contains("high") || t.Key.Contains("impact")).Value;
                
                if (advisorMetric != null)
                {
                    if ((advisorMetric.CurrentValue ?? 0.0) > 0 && advisorMetric.Direction == TrendDirection.Up)
                    {
                        return string.Format(translations["advisor_high_up"], advisorMetric.CurrentValue);
                    }
                    else if ((advisorMetric.CurrentValue ?? 0.0) > 0)
                    {
                        return string.Format(translations["advisor_high_stable"], advisorMetric.CurrentValue);
                    }
                    else
                    {
                        return translations["advisor_clean"];
                    }
                }
                break;

            case "tickets":
                var ticketMetric = trends.FirstOrDefault(t => 
                    t.Key.Contains("open") || t.Key.Contains("total") || t.Key.Contains("volume")).Value;
                
                if (ticketMetric != null)
                {
                    if (ticketMetric.Direction == TrendDirection.Up)
                    {
                        return string.Format(translations["tickets_up"], ticketMetric.CurrentValue);
                    }
                    else if (ticketMetric.Direction == TrendDirection.Down)
                    {
                        return string.Format(translations["tickets_down"], ticketMetric.CurrentValue);
                    }
                    else
                    {
                        return string.Format(translations["tickets_stable"], ticketMetric.CurrentValue);
                    }
                }
                break;

            case "quickreview":
                var qrMetric = trends.FirstOrDefault(t => 
                    t.Key.Contains("score")).Value;
                
                if (qrMetric != null)
                {
                    if ((qrMetric.CurrentValue ?? 0.0) >= 80)
                    {
                        return string.Format(translations["quickreview_good"], qrMetric.CurrentValue);
                    }
                    else if ((qrMetric.CurrentValue ?? 0.0) >= 60)
                    {
                        return string.Format(translations["quickreview_moderate"], qrMetric.CurrentValue);
                    }
                    else
                    {
                        return string.Format(translations["quickreview_poor"], qrMetric.CurrentValue);
                    }
                }
                break;
        }
        
        // Fallback: generic summary
        if (trends.Any())
        {
            var firstMetric = trends.First().Value;
            return $"{trends.Count} metric(s) tracked. Latest value: {firstMetric.CurrentValue:F2}, Trend: {firstMetric.Direction}.";
        }

        return string.Empty;
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        // Escape quotes and wrap in quotes if contains comma, quote, or newline
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}

