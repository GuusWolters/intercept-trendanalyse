using Microsoft.Extensions.Logging;

namespace Core.Metrics;

public class AdvisorMetrics : IMetricModule
{
    private readonly ILogger<AdvisorMetrics> _logger;

    public string ModuleName => "advisor";

    public AdvisorMetrics(ILogger<AdvisorMetrics> logger)
    {
        _logger = logger;
    }

    public async Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData)
    {
        _logger.LogInformation("=== AdvisorMetrics START ===");
        _logger.LogInformation("Received {Count} days of data", dailyData.Count);

        var dailyScores = new Dictionary<DateTime, Dictionary<string, double>>();

        foreach (var (date, datasets) in dailyData)
        {
            if (!datasets.TryGetValue("advisor_score", out var df) || df.Count == 0)
            {
                _logger.LogDebug("No advisor_score data for {Date}", date.ToString("yyyy-MM-dd"));
                continue;
            }

            _logger.LogInformation("Found {Count} advisor records for {Date}", df.Count, date.ToString("yyyy-MM-dd"));

            // Find relevant columns
            var categoryCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("category", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("pillar", StringComparison.OrdinalIgnoreCase));

            var currentScoreCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("currentscore", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("score", StringComparison.OrdinalIgnoreCase));

            var maxScoreCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("maxscore", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("maximum", StringComparison.OrdinalIgnoreCase));

            if (categoryCol == null || currentScoreCol == null)
            {
                _logger.LogWarning("Required columns not found in advisor data for {Date}", date.ToString("yyyy-MM-dd"));
                continue;
            }

            var categoryScores = new Dictionary<string, double>();
            double totalScore = 0;
            double totalMaxScore = 0;

            foreach (var row in df)
            {
                var category = row[categoryCol]?.ToString()?.Trim().ToLowerInvariant() ?? "unknown";
                
                if (double.TryParse(row[currentScoreCol]?.ToString() ?? "0", out var currentScore))
                {
                    // Normalize category name for consistency
                    var normalizedCategory = NormalizeCategory(category);
                    
                    categoryScores[normalizedCategory] = categoryScores.GetValueOrDefault(normalizedCategory) + currentScore;
                    totalScore += currentScore;

                    if (maxScoreCol != null && double.TryParse(row[maxScoreCol]?.ToString() ?? "0", out var maxScore))
                    {
                        totalMaxScore += maxScore;
                    }
                }
            }

            // Store scores for this date
            var scores = new Dictionary<string, double>();
            foreach (var (category, score) in categoryScores)
            {
                scores[$"advisor_score_{category}"] = score;
            }
            scores["advisor_total_score"] = totalScore;
            
            if (totalMaxScore > 0)
            {
                scores["advisor_potential_gap"] = totalMaxScore - totalScore;
            }

            dailyScores[date] = scores;

            _logger.LogDebug("Advisor scores for {Date}: Total={Total}, Categories={Categories}",
                date.ToString("yyyy-MM-dd"), totalScore, categoryScores.Count);
        }

        _logger.LogInformation("Total days with advisor data: {Count}", dailyScores.Count);

        if (dailyScores.Count == 0)
        {
            _logger.LogWarning("=== AdvisorMetrics: NO DATA - Returning empty ===");
            return new MetricResult();
        }

        // Build time series for each metric
        var allMetricNames = dailyScores.Values
            .SelectMany(d => d.Keys)
            .Distinct()
            .ToList();

        var series = new Dictionary<string, List<(DateTime, double)>>();

        foreach (var metricName in allMetricNames)
        {
            var metricSeries = new List<(DateTime, double)>();
            
            foreach (var (date, scores) in dailyScores.OrderBy(kv => kv.Key))
            {
                if (scores.TryGetValue(metricName, out var value))
                {
                    metricSeries.Add((date, value));
                }
                else
                {
                    // Forward fill: use previous value or 0
                    var prevValue = metricSeries.LastOrDefault().Item2;
                    metricSeries.Add((date, prevValue));
                }
            }

            series[metricName] = metricSeries;
        }

        _logger.LogInformation("=== AdvisorMetrics END - Generated {Count} metrics ===", series.Count);

        return new MetricResult
        {
            Series = series,
            Insights = new Dictionary<string, object>()
        };
    }

    private string NormalizeCategory(string category)
    {
        // Normalize common category names
        return category switch
        {
            var c when c.Contains("cost") => "cost",
            var c when c.Contains("security") => "security",
            var c when c.Contains("reliability") || c.Contains("reliable") => "reliability",
            var c when c.Contains("operational") || c.Contains("excellence") => "operational_excellence",
            var c when c.Contains("performance") || c.Contains("perf") => "performance",
            var c when c.Contains("highavailability") || c.Contains("high_availability") => "high_availability",
            _ => category.Replace(" ", "_").Replace("-", "_")
        };
    }
}

