using Microsoft.Extensions.Logging;

namespace Core.Metrics;

public class QuickReviewMetrics : IMetricModule
{
    private readonly ILogger<QuickReviewMetrics> _logger;

    public string ModuleName => "quickreview";

    public QuickReviewMetrics(ILogger<QuickReviewMetrics> logger)
    {
        _logger = logger;
    }

    public async Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData)
    {
        _logger.LogInformation("=== QuickReviewMetrics START ===");
        _logger.LogInformation("Received {Count} days of data", dailyData.Count);

        var dailyMetrics = new Dictionary<DateTime, Dictionary<string, double>>();

        foreach (var (date, datasets) in dailyData)
        {
            var metrics = new Dictionary<string, double>();

            // Process Recommendations
            if (datasets.TryGetValue("qr_recommendations", out var recommendations) && recommendations.Count > 0)
            {
                _logger.LogDebug("Processing {Count} recommendations for {Date}", 
                    recommendations.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_recommendations_count"] = recommendations.Count;

                // Try to count by status (open vs resolved)
                var statusCol = recommendations[0].Keys.FirstOrDefault(k =>
                    k.Contains("status", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("state", StringComparison.OrdinalIgnoreCase));

                if (statusCol != null)
                {
                    var resolvedCount = recommendations.Count(r =>
                    {
                        var status = r[statusCol]?.ToString()?.ToLowerInvariant() ?? "";
                        return status.Contains("resolved") || status.Contains("closed") || status.Contains("completed");
                    });
                    
                    metrics["qr_recommendations_resolved"] = resolvedCount;
                    metrics["qr_recommendations_open"] = recommendations.Count - resolvedCount;
                }
            }

            // Process Defender Recommendations
            if (datasets.TryGetValue("qr_defender", out var defender) && defender.Count > 0)
            {
                _logger.LogDebug("Processing {Count} defender recommendations for {Date}",
                    defender.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_defender_count"] = defender.Count;

                // Try to count by severity
                var severityCol = defender[0].Keys.FirstOrDefault(k =>
                    k.Contains("severity", StringComparison.OrdinalIgnoreCase));

                if (severityCol != null)
                {
                    var severityGroups = defender
                        .GroupBy(r => r[severityCol]?.ToString()?.Trim().ToLowerInvariant() ?? "unknown")
                        .ToDictionary(g => g.Key, g => g.Count());

                    foreach (var (severity, count) in severityGroups)
                    {
                        metrics[$"qr_defender_{severity}"] = count;
                    }
                }
            }

            // Process Inventory
            if (datasets.TryGetValue("qr_inventory", out var inventory) && inventory.Count > 0)
            {
                _logger.LogDebug("Processing {Count} inventory items for {Date}",
                    inventory.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_inventory_total"] = inventory.Count;

                // Group by resource type
                var typeCol = inventory[0].Keys.FirstOrDefault(k =>
                    k.Contains("type", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("resourcetype", StringComparison.OrdinalIgnoreCase));

                if (typeCol != null)
                {
                    var typeGroups = inventory
                        .GroupBy(r => r[typeCol]?.ToString()?.Trim().ToLowerInvariant() ?? "unknown")
                        .ToDictionary(g => g.Key, g => g.Count());

                    // Only add top resource types to avoid too many metrics
                    var topTypes = typeGroups
                        .OrderByDescending(kv => kv.Value)
                        .Take(10);

                    foreach (var (type, count) in topTypes)
                    {
                        var normalizedType = type
                            .Replace("microsoft.", "")
                            .Replace("/", "_")
                            .Replace(".", "_")
                            .ToLowerInvariant();
                        
                        metrics[$"qr_inventory_type_{normalizedType}"] = count;
                    }
                }
            }

            // Process Impacted Resources
            if (datasets.TryGetValue("qr_impacted", out var impacted) && impacted.Count > 0)
            {
                _logger.LogDebug("Processing {Count} impacted resources for {Date}",
                    impacted.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_impacted_count"] = impacted.Count;
            }

            // Process Out of Scope
            if (datasets.TryGetValue("qr_outofscope", out var outofscope) && outofscope.Count > 0)
            {
                _logger.LogDebug("Processing {Count} out-of-scope resources for {Date}",
                    outofscope.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_outofscope_count"] = outofscope.Count;

                // Calculate percentage if we have inventory total
                if (metrics.ContainsKey("qr_inventory_total") && metrics["qr_inventory_total"] > 0)
                {
                    metrics["qr_outofscope_pct"] = outofscope.Count / metrics["qr_inventory_total"];
                }
            }

            // Process QuickReview Advisor
            if (datasets.TryGetValue("qr_advisor", out var qrAdvisor) && qrAdvisor.Count > 0)
            {
                _logger.LogDebug("Processing {Count} QuickReview advisor items for {Date}",
                    qrAdvisor.Count, date.ToString("yyyy-MM-dd"));

                metrics["qr_advisor_count"] = qrAdvisor.Count;
            }

            if (metrics.Count > 0)
            {
                dailyMetrics[date] = metrics;
                _logger.LogDebug("QuickReview metrics for {Date}: {Count} metrics extracted",
                    date.ToString("yyyy-MM-dd"), metrics.Count);
            }
        }

        _logger.LogInformation("Total days with QuickReview data: {Count}", dailyMetrics.Count);

        if (dailyMetrics.Count == 0)
        {
            _logger.LogWarning("=== QuickReviewMetrics: NO DATA - Returning empty ===");
            return new MetricResult();
        }

        // Build time series for each metric
        var allMetricNames = dailyMetrics.Values
            .SelectMany(d => d.Keys)
            .Distinct()
            .ToList();

        var series = new Dictionary<string, List<(DateTime, double)>>();

        foreach (var metricName in allMetricNames)
        {
            var metricSeries = new List<(DateTime, double)>();

            foreach (var (date, metrics) in dailyMetrics.OrderBy(kv => kv.Key))
            {
                // Use 0 for missing values (assumes no change or not applicable)
                var value = metrics.GetValueOrDefault(metricName, 0);
                metricSeries.Add((date, value));
            }

            series[metricName] = metricSeries;
        }

        _logger.LogInformation("=== QuickReviewMetrics END - Generated {Count} metrics ===", series.Count);

        return new MetricResult
        {
            Series = series,
            Insights = new Dictionary<string, object>()
        };
    }
}

