using Core.Models;

namespace Core.Analysis;

public interface ITrendAnalyzer
{
    TrendResult AnalyzeMetricTrend(
        List<(DateTime Date, double Value)> series,
        string metricName,
        int windowDays = 30,
        double slopeThreshold = 0.05,
        double zThreshold = 3.0);
}