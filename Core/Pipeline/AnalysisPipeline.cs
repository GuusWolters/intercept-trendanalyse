using Core.Analysis;
using Core.IO;
using Core.Metrics;
using Core.Models;
using Core.Reporting;
using MathNet.Numerics.Statistics;
using Microsoft.Extensions.Logging;

namespace Core.Pipeline;

public class AnalysisPipeline : IAnalysisPipeline
{
    private readonly IDataLoader _dataLoader;
    private readonly ITrendAnalyzer _trendAnalyzer;
    private readonly IReportGenerator _reportGenerator;
    private readonly IReportGenerator _csvReportGenerator;
    private readonly MetricModuleRegistry _metricRegistry;
    private readonly ILogger<AnalysisPipeline> _logger;

    public AnalysisPipeline(
        IDataLoader dataLoader,
        ITrendAnalyzer trendAnalyzer,
        IReportGenerator reportGenerator,
        MetricModuleRegistry metricRegistry,
        ILogger<AnalysisPipeline> logger,
        ILoggerFactory loggerFactory)
    {
        _dataLoader = dataLoader;
        _trendAnalyzer = trendAnalyzer;
        _reportGenerator = reportGenerator;
        _csvReportGenerator = new CsvReportGenerator(loggerFactory.CreateLogger<CsvReportGenerator>());
        _metricRegistry = metricRegistry;
        _logger = logger;
    }

    public async Task RunPipelineAsync(string companyName, string dataDir, string outDir, AnalysisConfig config)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd");
        var outPath = Path.Combine(outDir, timestamp);  // NEW
        Directory.CreateDirectory(outPath);

        // 1. Discovery
        _logger.LogInformation("[{Company}] Scanning for data...", companyName);
        var dateFolders = await _dataLoader.ScanDateFoldersAsync(dataDir);
        
        if (!dateFolders.Any())
        {
            _logger.LogError("[{Company}] No data folders found. Skipping.", companyName);
            return;
        }

        // 2. Loading
        _logger.LogInformation("[{Company}] Loading data from {Count} days...", 
            companyName, dateFolders.Count);
        
        var dailyData = new Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>>();
        foreach (var (date, folder) in dateFolders)
        {
            dailyData[date] = await _dataLoader.LoadDailyDataAsync(folder);
        }

        // 3. Compute Metrics
        _logger.LogInformation("[{Company}] Computing metrics...", companyName);
        var domainResults = new Dictionary<string, DomainResult>();
        var globalSeries = new Dictionary<string, List<(DateTime, double)>>();

        foreach (var (domain, module) in _metricRegistry.GetAllModules())
        {
            if (!config.Metrics.TryGetValue(domain, out var settings) || !settings.Enabled)
                continue;

            _logger.LogInformation("[{Company}] Processing domain: {Domain}", companyName, domain);
            var result = await module.ComputeAsync(dailyData);

            // Trend Analysis
            var trendMap = new Dictionary<string, TrendResult>();
            foreach (var (metricName, series) in result.Series)
            {
                var trendResult = _trendAnalyzer.AnalyzeMetricTrend(
                    series,
                    metricName,
                    config.Analysis.WindowDays,
                    config.Thresholds.SlopeUp,
                    config.Thresholds.ZScoreAnomaly
                );
                trendMap[metricName] = trendResult;

                // Add to global series for correlations
                globalSeries[metricName] = series;
            }

            domainResults[domain] = new DomainResult
            {
                Trends = trendMap,
                Insights = result.Insights
            };
        }

        // 4. Correlations
        _logger.LogInformation("[{Company}] Analyzing correlations...", companyName);
        var correlations = AnalyzeCorrelations(globalSeries);
        domainResults["global_correlations"] = new DomainResult
        {
            Insights = new Dictionary<string, object> { ["correlations"] = correlations }
        };

        // 5. Generate Reports
        _logger.LogInformation("[{Company}] Generating reports...", companyName);
        
        var (startDate, endDate) = GetDateRange(globalSeries, config.Analysis.WindowDays);

        // Generate Markdown reports
        await _reportGenerator.GenerateReportAsync(
            companyName, domainResults, 
            Path.Combine(outPath, "trends_report.md"),
            startDate, endDate, "en");

        await _reportGenerator.GenerateReportAsync(
            companyName, domainResults,
            Path.Combine(outPath, "trends_report_nl.md"),
            startDate, endDate, "nl");

        // Generate CSV reports
        await _csvReportGenerator.GenerateReportAsync(
            companyName, domainResults,
            Path.Combine(outPath, "trends_report.csv"),
            startDate, endDate, "en");
        
        _logger.LogInformation("[{Company}] Done. Reports saved to {Path}", companyName, outPath);
    }

    private List<string> AnalyzeCorrelations(
        Dictionary<string, List<(DateTime, double)>> globalSeries)
    {
        var correlations = new List<string>();

        if (globalSeries.TryGetValue("ticket_total_volume", out var tickets) &&
            globalSeries.TryGetValue("backup_failed_count", out var backups))
        {
            // Find common dates
            var ticketDict = tickets.ToDictionary(t => t.Item1, t => t.Item2);
            var backupDict = backups.ToDictionary(b => b.Item1, b => b.Item2);
            
            var commonDates = ticketDict.Keys.Intersect(backupDict.Keys).ToList();
            
            if (commonDates.Count > 5)
            {
                var ticketValues = commonDates.Select(d => ticketDict[d]).ToArray();
                var backupValues = commonDates.Select(d => backupDict[d]).ToArray();
                
                var correlation = Correlation.Pearson(ticketValues, backupValues);
                
                correlations.Add($"Correlation between Ticket Volume and Backup Failures: {correlation:F2}");
                
                if (correlation > 0.5)
                {
                    correlations.Add("  -> Strong positive correlation: Backup failures might be driving tickets.");
                }
            }
        }

        return correlations;
    }

    private (DateTime? Start, DateTime? End) GetDateRange(
        Dictionary<string, List<(DateTime, double)>> globalSeries, int windowDays)
    {
        if (!globalSeries.Any()) return (null, null);

        var allDates = globalSeries.Values
            .SelectMany(s => s.Select(t => t.Item1))
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (!allDates.Any()) return (null, null);

        var windowStart = allDates.TakeLast(windowDays).First();
        var windowEnd = allDates.Last();

        return (windowStart, windowEnd);
    }
}
