namespace Core.Models;

/// <summary>
/// Represents the result of a trend analysis for a specific metric.
/// </summary>
public record TrendResult
{
    public string MetricName { get; init; } = string.Empty;
    public double? CurrentValue { get; init; }
    public double? PreviousValue { get; init; }
    public double? ChangePercentage { get; init; }
    public TrendDirection Direction { get; init; }
    public double? Slope { get; init; }
    public bool IsAnomaly { get; init; }
    public string Description { get; init; } = string.Empty;
    public double? MinValue { get; init; }
    public double? MaxValue { get; init; }
    public double? MeanValue { get; init; }
}

public enum TrendDirection
{
    Up,
    Down,
    Stable,
    InsufficientData,
    NoData
}