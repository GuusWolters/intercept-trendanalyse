using Microsoft.Extensions.Logging;

namespace Core.Metrics;

public class BackupMetrics : IMetricModule
{
    private readonly ILogger<BackupMetrics> _logger;

    public string ModuleName => "backup";

    public BackupMetrics(ILogger<BackupMetrics> logger)
    {
        _logger = logger;
    }

    public async Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData)
    {
        _logger.LogInformation("=== BackupMetrics START ===");
        _logger.LogInformation("Received {Count} days of data", dailyData.Count);

        var statsList = new List<BackupStats>();
        var failureReasons = new Dictionary<string, int>();

        foreach (var (date, datasets) in dailyData)
        {
            if (!datasets.TryGetValue("backup_jobs", out var df) || df.Count == 0)
            {
                _logger.LogDebug("No backup_jobs data for {Date}", date.ToString("yyyy-MM-dd"));
                continue;
            }

            _logger.LogInformation("Found {Count} backup job records for {Date}", df.Count, date.ToString("yyyy-MM-dd"));

            int totalJobs = 0;
            int successCount = 0;
            int failedCount = 0;

            // Try to find aggregate columns first (TotalJobs, SuccessfulJobs)
            var totalJobsCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("totaljobs", StringComparison.OrdinalIgnoreCase));
            var successJobsCol = df[0].Keys.FirstOrDefault(k =>
                k.Contains("successfuljobs", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("succeededjobs", StringComparison.OrdinalIgnoreCase));

            if (totalJobsCol != null && successJobsCol != null)
            {
                // Aggregate format
                _logger.LogDebug("Using aggregate format for backup data");
                
                foreach (var row in df)
                {
                    if (int.TryParse(row[totalJobsCol]?.ToString() ?? "0", out var total))
                        totalJobs += total;
                    if (int.TryParse(row[successJobsCol]?.ToString() ?? "0", out var success))
                        successCount += success;
                }
                
                failedCount = totalJobs - successCount;

                // Try to extract failure reasons
                var failureReasonsCol = df[0].Keys.FirstOrDefault(k =>
                    k.Contains("failedjobreasons", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("failurereasons", StringComparison.OrdinalIgnoreCase));

                if (failureReasonsCol != null)
                {
                    foreach (var row in df)
                    {
                        var reason = row[failureReasonsCol]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(reason) && reason.ToLower() != "n/a")
                        {
                            failureReasons[reason] = failureReasons.GetValueOrDefault(reason) + 1;
                        }
                    }
                }
            }
            else
            {
                // Granular format (each row is a job)
                _logger.LogDebug("Using granular format for backup data");
                totalJobs = df.Count;

                var statusCol = df[0].Keys.FirstOrDefault(k =>
                    k.Contains("status", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("jobstate", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("state", StringComparison.OrdinalIgnoreCase));

                if (statusCol != null)
                {
                    foreach (var row in df)
                    {
                        var status = row[statusCol]?.ToString()?.ToLowerInvariant() ?? "";
                        if (status.Contains("success") || status.Contains("completed"))
                        {
                            successCount++;
                        }
                    }
                    failedCount = totalJobs - successCount;

                    // Extract failure reasons from failed jobs
                    var reasonCol = df[0].Keys.FirstOrDefault(k =>
                        k.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                        k.Contains("failure", StringComparison.OrdinalIgnoreCase) ||
                        k.Contains("reason", StringComparison.OrdinalIgnoreCase) ||
                        k.Contains("message", StringComparison.OrdinalIgnoreCase));

                    if (reasonCol != null)
                    {
                        foreach (var row in df)
                        {
                            var status = row[statusCol]?.ToString()?.ToLowerInvariant() ?? "";
                            if (!status.Contains("success") && !status.Contains("completed"))
                            {
                                var reason = row[reasonCol]?.ToString()?.Trim();
                                if (!string.IsNullOrWhiteSpace(reason))
                                {
                                    failureReasons[reason] = failureReasons.GetValueOrDefault(reason) + 1;
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Can't determine success/failure, assume all successful
                    _logger.LogWarning("No status column found for backup jobs on {Date}", date.ToString("yyyy-MM-dd"));
                    successCount = totalJobs;
                }
            }

            double successRate = totalJobs > 0 ? (double)successCount / totalJobs : 1.0;

            statsList.Add(new BackupStats
            {
                Date = date,
                TotalJobs = totalJobs,
                SuccessCount = successCount,
                FailedCount = failedCount,
                SuccessRate = successRate
            });

            _logger.LogDebug("Backup stats for {Date}: Total={Total}, Success={Success}, Failed={Failed}, Rate={Rate:P2}",
                date.ToString("yyyy-MM-dd"), totalJobs, successCount, failedCount, successRate);
        }

        _logger.LogInformation("Total stats collected: {Count}", statsList.Count);

        if (statsList.Count == 0)
        {
            _logger.LogWarning("=== BackupMetrics: NO DATA - Returning empty ===");
            return new MetricResult();
        }

        // Convert to time series
        var series = new Dictionary<string, List<(DateTime, double)>>
        {
            ["backup_total_jobs"] = statsList.Select(s => (s.Date, (double)s.TotalJobs)).ToList(),
            ["backup_success_count"] = statsList.Select(s => (s.Date, (double)s.SuccessCount)).ToList(),
            ["backup_failed_count"] = statsList.Select(s => (s.Date, (double)s.FailedCount)).ToList(),
            ["backup_success_rate"] = statsList.Select(s => (s.Date, s.SuccessRate)).ToList()
        };

        var topFailureReasons = failureReasons
            .OrderByDescending(kv => kv.Value)
            .Take(5)
            .Select(kv => new { Reason = kv.Key, Count = kv.Value })
            .ToList();

        _logger.LogInformation("=== BackupMetrics END - Generated {Count} metrics ===", series.Count);

        return new MetricResult
        {
            Series = series,
            Insights = new Dictionary<string, object>
            {
                ["top_failure_reasons"] = topFailureReasons
            }
        };
    }

    private record BackupStats
    {
        public DateTime Date { get; init; }
        public int TotalJobs { get; init; }
        public int SuccessCount { get; init; }
        public int FailedCount { get; init; }
        public double SuccessRate { get; init; }
    }
}

