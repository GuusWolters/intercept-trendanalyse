namespace Core.Models;

public record DomainResult
{
    public Dictionary<string, TrendResult> Trends { get; init; } = new();
    public Dictionary<string, object> Insights { get; init; } = new();
}