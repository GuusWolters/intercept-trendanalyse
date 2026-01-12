using Microsoft.Extensions.Logging;

namespace Core.Metrics;

public class TicketsMetrics : IMetricModule
{
    private readonly ILogger<TicketsMetrics> _logger;

    public string ModuleName => "tickets";

    public TicketsMetrics(ILogger<TicketsMetrics> logger)
    {
        _logger = logger;
    }

    public async Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData)
    {
        _logger.LogInformation("=== TicketsMetrics START ===");
        _logger.LogInformation("Received {Count} days of data", dailyData.Count);

        var dailyMetrics = new Dictionary<DateTime, Dictionary<string, double>>();

        foreach (var (date, datasets) in dailyData)
        {
            if (!datasets.TryGetValue("ticket_stats", out var df) || df.Count == 0)
            {
                _logger.LogDebug("No ticket_stats data for {Date}", date.ToString("yyyy-MM-dd"));
                continue;
            }

            _logger.LogInformation("Found {Count} ticket statistics records for {Date}", df.Count, date.ToString("yyyy-MM-dd"));

            var metrics = new Dictionary<string, double>();

            // Try to detect format: Key-Value pairs or Raw ticket list
            var nameCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("name", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("metric", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("type", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("category", StringComparison.OrdinalIgnoreCase));

            var valueCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("value", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("count", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("total", StringComparison.OrdinalIgnoreCase));

            if (nameCol != null && valueCol != null)
            {
                // Key-Value format: Each row has a metric name and value
                _logger.LogDebug("Using key-value format for ticket data");

                foreach (var row in df)
                {
                    var metricName = row[nameCol]?.ToString()?.Trim().ToLowerInvariant() ?? "";
                    var valueStr = row[valueCol]?.ToString() ?? "0";

                    if (!string.IsNullOrWhiteSpace(metricName) && double.TryParse(valueStr, out var value))
                    {
                        // Normalize metric name
                        var normalizedName = "ticket_" + metricName
                            .Replace(" ", "_")
                            .Replace("-", "_")
                            .Replace("(", "")
                            .Replace(")", "");

                        metrics[normalizedName] = value;
                    }
                }
            }
            else
            {
                // Raw list format: Count rows as volume snapshot
                _logger.LogDebug("Using raw list format for ticket data - counting rows");
                metrics["ticket_volume_snapshot"] = df.Count;
                
                // Try to count by status if available
                var statusCol = df[0].Keys.FirstOrDefault(k =>
                    k.Contains("status", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("state", StringComparison.OrdinalIgnoreCase));

                if (statusCol != null)
                {
                    var statusGroups = df
                        .GroupBy(row => row[statusCol]?.ToString()?.Trim().ToLowerInvariant() ?? "unknown")
                        .ToDictionary(g => g.Key, g => g.Count());

                    foreach (var (status, count) in statusGroups)
                    {
                        var normalizedStatus = status.Replace(" ", "_").Replace("-", "_");
                        metrics[$"ticket_status_{normalizedStatus}"] = count;
                    }
                }
            }

            // Always add a total volume metric
            if (!metrics.ContainsKey("ticket_total_volume"))
            {
                metrics["ticket_total_volume"] = metrics.Values.Sum();
            }

            dailyMetrics[date] = metrics;

            _logger.LogDebug("Ticket metrics for {Date}: {Count} metrics extracted", 
                date.ToString("yyyy-MM-dd"), metrics.Count);
        }

        _logger.LogInformation("Total days with ticket data: {Count}", dailyMetrics.Count);

        if (dailyMetrics.Count == 0)
        {
            _logger.LogWarning("=== TicketsMetrics: NO DATA - Returning empty ===");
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
                var value = metrics.GetValueOrDefault(metricName, 0);
                metricSeries.Add((date, value));
            }

            series[metricName] = metricSeries;
        }

        _logger.LogInformation("=== TicketsMetrics END - Generated {Count} metrics ===", series.Count);

        return new MetricResult
        {
            Series = series,
            Insights = new Dictionary<string, object>()
        };
    }
}

