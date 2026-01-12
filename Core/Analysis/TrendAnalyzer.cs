using Core.Models;
using MathNet.Numerics;
using MathNet.Numerics.Statistics;
using Microsoft.Extensions.Logging;

namespace Core.Analysis;

public class TrendAnalyzer : ITrendAnalyzer
{
    private readonly ILogger _logger;

    public TrendAnalyzer(ILogger<TrendAnalyzer> logger)
    {
        _logger = logger;
    }

    private double CalculateSlope(List<double> values)
    {
        if (values.Count < 2) return 0.0;

        try
        {
            var x = Enumerable.Range(0, values.Count).Select(i => (double)i).ToArray();
            var (intercept, slope) = Fit.Line(x, values.ToArray());
            return slope;
        }
        catch
        {
            return 0.0;
        }
    }

    private bool DetectAnomalyZScore(List<double> values, double threshold = 3.0)
    {
        if (values.Count < 3) return false;

        var mean = values.Mean();
        var stdDev = values.StandardDeviation();

        if (stdDev == 0) return false;

        var lastValue = values[^1];
        var zScore = Math.Abs((lastValue - mean) / stdDev);

        return zScore > threshold;
    }

    public TrendResult AnalyzeMetricTrend(
        List<(DateTime Date, double Value)> series,
        string metricName,
        int windowDays = 30,
        double slopeThreshold = 0.05,
        double zThreshold = 3.0)
    {
        // Sort and take last 'windowDays' entries
        var sorted = series.OrderBy(s => s.Date).TakeLast(windowDays).ToList();

        if (sorted.Count == 0)
        {
            return new TrendResult
            {
                MetricName = metricName,
                Direction = TrendDirection.NoData,
                Description = "No data available"
            };
        }

        var values = sorted.Select(s => s.Value).ToList();
        var currentValue = values[^1];
        var minValue = values.Min();
        var maxValue = values.Max();
        var meanValue = values.Average();

        if (sorted.Count < 2)
        {
            return new TrendResult
            {
                MetricName = metricName,
                CurrentValue = currentValue,
                Direction = TrendDirection.InsufficientData,
                Description = "Not enough history",
                MinValue = minValue,
                MaxValue = maxValue,
                MeanValue = meanValue
            };
        }

        var previousValue = values[0];
        var changePercentage = previousValue != 0 
            ? (currentValue - previousValue) / Math.Abs(previousValue)
            : (currentValue != 0 ? 1.0 : 0.0);

        var slope = CalculateSlope(values);

        var direction = slope switch
        {
            > 0 when slope > slopeThreshold => TrendDirection.Up,
            < 0 when slope < -slopeThreshold => TrendDirection.Down,
            _ => TrendDirection.Stable
        };

        var isAnomaly = DetectAnomalyZScore(values, zThreshold);

        var description = $"Value: {currentValue:F2}. ";
        if (isAnomaly)
        {
            description += $"ANOMALY detected (Z-score > {zThreshold}). ";
        }
        description += $"Trend is {direction} (slope={slope:F3}).";

        return new TrendResult
        {
            MetricName = metricName,
            CurrentValue = currentValue,
            PreviousValue = previousValue,
            ChangePercentage = changePercentage,
            Direction = direction,
            Slope = slope,
            IsAnomaly = isAnomaly,
            Description = description,
            MinValue = minValue,
            MaxValue = maxValue,
            MeanValue = meanValue
        };
    }
}