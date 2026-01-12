namespace Core.Metrics;

public interface IMetricModule
{
    string ModuleName { get; }
    Task<MetricResult> ComputeAsync(
        Dictionary<DateTime, Dictionary<string, List<Dictionary<string, object>>>> dailyData);
}

public record MetricResult
{
    public Dictionary<string, List<(DateTime Date, double Value)>> Series { get; init; } = new();
    public Dictionary<string, object> Insights { get; init; } = new();
}