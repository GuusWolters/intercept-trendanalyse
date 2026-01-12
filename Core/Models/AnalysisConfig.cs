namespace Core.Models;

public class AnalysisConfig
{
    public AnalysisSettings Analysis { get; set; } = new();
    public ThresholdSettings Thresholds { get; set; } = new();
    public LoggingSettings Logging { get; set; } = new();
    public PathSettings Paths { get; set; } = new();
    public Dictionary<string, MetricSettings> Metrics { get; set; } = new();
}

public class AnalysisSettings
{
    public int WindowDays { get; set; } = 30;
    public int MinDataPoints { get; set; } = 3;
}

public class ThresholdSettings
{
    public double ZScoreAnomaly { get; set; } = 3.0;
    public double SlopeUp { get; set; } = 0.5;
    public double SlopeDown { get; set; } = -0.5;
    public double SignificantChangePercentage { get; set; } = 0.10;
}

public class LoggingSettings
{
    public string Level { get; set; } = "INFO";
}

public class PathSettings
{
    public string DefaultOut { get; set; } = "./out";
}

public class MetricSettings
{
    public bool Enabled { get; set; } = true;
}