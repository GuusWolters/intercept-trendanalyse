using Microsoft.Extensions.Logging;

namespace Core.Metrics;

public class SecurityMetrics : IMetricModule
{
    private readonly ILogger _logger;

    public string ModuleName => "security";

    public SecurityMetrics(ILogger<SecurityMetrics> logger)
    {
        _logger = logger;
    }

    public async Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData)
    {
        var statsList = new List<SecurityStats>();
        var allAlerts = new Dictionary<string, int>();

        foreach (var (date, datasets) in dailyData)
        {
            if (!datasets.TryGetValue("security_alerts", out var df) || df.Count == 0)
                continue;

            var total = df.Count;

            // Severity counts
            var severityColumn = df[0].Keys.FirstOrDefault(k => 
                k.Contains("severity", StringComparison.OrdinalIgnoreCase));
            
            var (high, medium, low) = severityColumn != null 
                ? CountSeverities(df, severityColumn) 
                : (0, 0, 0);

            // Status counts
            var statusColumn = df[0].Keys.FirstOrDefault(k => 
                k.Contains("status") || k.Contains("state"));
            
            var (resolved, active) = statusColumn != null 
                ? CountStatuses(df, statusColumn, total) 
                : (0, total);

            statsList.Add(new SecurityStats
            {
                Date = date,
                TotalAlerts = total,
                HighSeverity = high,
                MediumSeverity = medium,
                LowSeverity = low,
                Resolved = resolved,
                Active = active
            });

            // Collect alert names for top alerts analysis
            var nameColumn = df[0].Keys.FirstOrDefault(k => 
                k.Contains("displayname") || k.Contains("alertname") || k.Contains("title"));
            
            if (nameColumn != null)
            {
                var names = df.Select(r => r[nameColumn]?.ToString() ?? "Unknown")
                    .GroupBy(n => n)
                    .ToDictionary(g => g.Key, g => g.Count());
                
                foreach (var (name, count) in names)
                {
                    allAlerts[name] = allAlerts.GetValueOrDefault(name) + count;
                }
            }
        }

        if (statsList.Count == 0)
        {
            return new MetricResult();
        }

        // Convert to time series
        var series = new Dictionary<string, List<(DateTime, double)>>
        {
            ["security_total_alerts"] = statsList.Select(s => (s.Date, (double)s.TotalAlerts)).ToList(),
            ["security_high_severity"] = statsList.Select(s => (s.Date, (double)s.HighSeverity)).ToList(),
            ["security_medium_severity"] = statsList.Select(s => (s.Date, (double)s.MediumSeverity)).ToList(),
            ["security_low_severity"] = statsList.Select(s => (s.Date, (double)s.LowSeverity)).ToList(),
            ["security_resolved"] = statsList.Select(s => (s.Date, (double)s.Resolved)).ToList(),
            ["security_active"] = statsList.Select(s => (s.Date, (double)s.Active)).ToList()
        };

        var topAlerts = allAlerts.OrderByDescending(kv => kv.Value)
            .Take(5)
            .Select(kv => new { Alert = kv.Key, Count = kv.Value })
            .ToList();

        return new MetricResult
        {
            Series = series,
            Insights = new Dictionary<string, object>
            {
                ["top_alerts"] = topAlerts
            }
        };
    }

    private (int High, int Medium, int Low) CountSeverities(
        List<Dictionary<string, object>> df, string column)
    {
        var counts = df.Select(r => r[column]?.ToString()?.ToLowerInvariant() ?? "")
            .GroupBy(s => s)
            .ToDictionary(g => g.Key, g => g.Count());

        return (
            counts.GetValueOrDefault("high"),
            counts.GetValueOrDefault("medium"),
            counts.GetValueOrDefault("low")
        );
    }

    private (int Resolved, int Active) CountStatuses(
        List<Dictionary<string, object>> df, string column, int total)
    {
        var resolved = df.Count(r =>
        {
            var status = r[column]?.ToString()?.ToLowerInvariant() ?? "";
            return status.Contains("resolved") || status.Contains("closed");
        });

        return (resolved, total - resolved);
    }

    private record SecurityStats
    {
        public DateTime Date { get; init; }
        public int TotalAlerts { get; init; }
        public int HighSeverity { get; init; }
        public int MediumSeverity { get; init; }
        public int LowSeverity { get; init; }
        public int Resolved { get; init; }
        public int Active { get; init; }
    }
}