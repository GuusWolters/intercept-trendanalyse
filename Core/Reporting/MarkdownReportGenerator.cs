using System.Text;
using Core.Models;
using Microsoft.Extensions.Logging;

namespace Core.Reporting;

public class MarkdownReportGenerator : IReportGenerator
{
    private readonly ILogger<MarkdownReportGenerator> _logger;

    public MarkdownReportGenerator(ILogger<MarkdownReportGenerator> logger)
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
        var translations = Translations.GetTranslations(language);
        var sb = new StringBuilder();

        // Header
        sb.AppendLine($"# {translations["title"]} - {companyName.ToUpperInvariant()}");
        sb.AppendLine($"{translations["generated_on"]}: {DateTime.Now:yyyy-MM-dd HH:mm}");

        if (startDate.HasValue && endDate.HasValue)
        {
            sb.AppendLine($"**{translations["period"]}**: {startDate:yyyy-MM-dd} {translations["to"]} {endDate:yyyy-MM-dd}");
        }

        sb.AppendLine();

        // Narrative summary
        GenerateNarrativeSummary(sb, analysisResults, translations);

        // Executive summary
        GenerateExecutiveSummary(sb, analysisResults, translations);

        // Domain sections
        GenerateDomainSections(sb, analysisResults, translations);

        // Correlations
        GenerateCorrelations(sb, analysisResults, translations);

        // Legend
        GenerateLegend(sb, translations);

        await File.WriteAllTextAsync(outputPath, sb.ToString());
        _logger.LogInformation("Report generated at {Path}", outputPath);
    }

    private void GenerateNarrativeSummary(
        StringBuilder sb, 
        Dictionary<string, DomainResult> analysisResults,
        Dictionary<string, string> translations)
    {
        sb.AppendLine($"## {translations["simple_overview"]}");
        sb.AppendLine(translations["simple_desc"]);
        sb.AppendLine();

        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;

            var trends = data.Trends;
            if (trends.Count == 0) continue;

            // Domain-specific narrative logic
            var narrativeGenerated = false;
            
            switch (domain)
            {
                case "security":
                    // Try multiple metric names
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
                        sb.AppendLine(translations[key]);
                        narrativeGenerated = true;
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
                            sb.AppendLine(string.Format(translations["backup_fail"], successRate * 100));
                        }
                        else if ((backupMetric.MinValue ?? 1.0) < 1.0)
                        {
                            sb.AppendLine(string.Format(translations["backup_past_fail"], (backupMetric.MinValue ?? 0.0) * 100));
                        }
                        else
                        {
                            sb.AppendLine(translations["backup_safe"]);
                        }
                        narrativeGenerated = true;
                    }
                    break;

                case "advisor":
                    var advisorMetric = trends.FirstOrDefault(t => 
                        t.Key.Contains("high") || t.Key.Contains("impact")).Value;
                    
                    if (advisorMetric != null)
                    {
                        if ((advisorMetric.CurrentValue ?? 0.0) > 0 && advisorMetric.Direction == TrendDirection.Up)
                        {
                            sb.AppendLine(string.Format(translations["advisor_high_up"], advisorMetric.CurrentValue));
                        }
                        else if ((advisorMetric.CurrentValue ?? 0.0) > 0)
                        {
                            sb.AppendLine(string.Format(translations["advisor_high_stable"], advisorMetric.CurrentValue));
                        }
                        else
                        {
                            sb.AppendLine(translations["advisor_clean"]);
                        }
                        narrativeGenerated = true;
                    }
                    break;

                case "tickets":
                    var ticketMetric = trends.FirstOrDefault(t => 
                        t.Key.Contains("open") || t.Key.Contains("total") || t.Key.Contains("volume")).Value;
                    
                    if (ticketMetric != null)
                    {
                        if (ticketMetric.Direction == TrendDirection.Up)
                        {
                            sb.AppendLine(string.Format(translations["tickets_up"], ticketMetric.CurrentValue));
                        }
                        else if (ticketMetric.Direction == TrendDirection.Down)
                        {
                            sb.AppendLine(string.Format(translations["tickets_down"], ticketMetric.CurrentValue));
                        }
                        else
                        {
                            sb.AppendLine(string.Format(translations["tickets_stable"], ticketMetric.CurrentValue));
                        }
                        narrativeGenerated = true;
                    }
                    break;

                case "quickreview":
                    var qrMetric = trends.FirstOrDefault(t => 
                        t.Key.Contains("score")).Value;
                    
                    if (qrMetric != null)
                    {
                        if ((qrMetric.CurrentValue ?? 0.0) >= 80)
                        {
                            sb.AppendLine(string.Format(translations["quickreview_good"], qrMetric.CurrentValue));
                        }
                        else if ((qrMetric.CurrentValue ?? 0.0) >= 60)
                        {
                            sb.AppendLine(string.Format(translations["quickreview_moderate"], qrMetric.CurrentValue));
                        }
                        else
                        {
                            sb.AppendLine(string.Format(translations["quickreview_poor"], qrMetric.CurrentValue));
                        }
                        narrativeGenerated = true;
                    }
                    break;
            }
            
            // Fallback: if no narrative was generated, show generic summary
            if (!narrativeGenerated && trends.Any())
            {
                var firstMetric = trends.First().Value;
                sb.AppendLine($"**{domain.ToUpper()}**: {trends.Count} metric(s) tracked. " +
                             $"Latest value: {firstMetric.CurrentValue:F2}, Trend: {firstMetric.Direction}.");
            }
        }

        sb.AppendLine();
        sb.AppendLine("---");
    }

    private void GenerateExecutiveSummary(
        StringBuilder sb,
        Dictionary<string, DomainResult> analysisResults,
        Dictionary<string, string> translations)
    {
        sb.AppendLine($"## {translations["exec_summary"]}");

        var anomalies = new List<string>();
        var risks = new List<string>();

        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;

            foreach (var (metric, result) in data.Trends)
            {
                if (result.IsAnomaly)
                {
                    anomalies.Add($"- **{domain.ToUpperInvariant()}**: {metric} is anomalous (Z-score > threshold). Current: {result.CurrentValue:F2}");
                }

                if (metric.Contains("success_rate") && result.CurrentValue < 1.0 && 
                    result.Direction == TrendDirection.Down)
                {
                    risks.Add($"- **{domain.ToUpperInvariant()}**: {metric} is declining. Value: {result.CurrentValue:P2}");
                }
            }
        }

        if (anomalies.Any())
        {
            sb.AppendLine($"### {translations["anomalies"]}");
            anomalies.ForEach(a => sb.AppendLine(a));
        }
        else
        {
            sb.AppendLine(translations["no_anomalies"]);
        }

        if (risks.Any())
        {
            sb.AppendLine($"### {translations["risks"]}");
            risks.ForEach(r => sb.AppendLine(r));
        }

        sb.AppendLine();
        sb.AppendLine("---");
    }

    private void GenerateDomainSections(
        StringBuilder sb,
        Dictionary<string, DomainResult> analysisResults,
        Dictionary<string, string> translations)
    {
        foreach (var (domain, data) in analysisResults)
        {
            if (domain == "global_correlations") continue;

            // sb.AppendLine($"## {domain.CapitalizeFirst()}");
            sb.AppendLine($"## {domain}");

            if (data.Trends.Any())
            {
                // Table header
                sb.AppendLine($"| {translations["col_metric"]} | {translations["col_current"]} | " +
                             $"{translations["col_min"]} | {translations["col_max"]} | " +
                             $"{translations["col_avg"]} | {translations["col_trend"]} | " +
                             $"{translations["col_analysis"]} |");
                sb.AppendLine("|---|---|---|---|---|---|---|");

                // Table rows
                foreach (var (metric, result) in data.Trends)
                {
                    var curr = result.CurrentValue?.ToString("F2") ?? "N/A";
                    var min = result.MinValue?.ToString("F2") ?? "N/A";
                    var max = result.MaxValue?.ToString("F2") ?? "N/A";
                    var avg = result.MeanValue?.ToString("F2") ?? "N/A";
                    var analysis = result.Description;

                    if (metric.Contains("success") && result.Direction == TrendDirection.Down)
                    {
                        analysis += $" <br> **{translations["action_investigate"]}**";
                    }

                    sb.AppendLine($"| {metric} | {curr} | {min} | {max} | {avg} | {result.Direction} | {analysis} |");
                }
            }

            sb.AppendLine();
        }
    }

    private void GenerateCorrelations(
        StringBuilder sb,
        Dictionary<string, DomainResult> analysisResults,
        Dictionary<string, string> translations)
    {
        sb.AppendLine($"## {translations["correlations"]}");
        sb.AppendLine(translations["corr_desc"]);
        sb.AppendLine(translations["corr_logic"]);

        // Add correlation results if available
        if (analysisResults.TryGetValue("global_correlations", out var corrData) && 
            corrData.Insights.TryGetValue("correlations", out var corrs))
        {
            var correlationList = corrs as List<string>;
            if (correlationList?.Any() == true)
            {
                correlationList.ForEach(c => sb.AppendLine($"- {c}"));
            }
            else
            {
                sb.AppendLine(translations["insufficient_data"]);
            }
        }
        else
        {
            sb.AppendLine(translations["insufficient_data"]);
        }

        sb.AppendLine();
        sb.AppendLine("---");
    }

    private void GenerateLegend(StringBuilder sb, Dictionary<string, string> translations)
    {
        sb.AppendLine($"**{translations["legend"]}**:");
        sb.AppendLine(translations["legend_current"]);
        sb.AppendLine(translations["legend_min"]);
        sb.AppendLine(translations["legend_max"]);
        sb.AppendLine(translations["legend_avg"]);
        sb.AppendLine(translations["legend_trend"]);
    }
}