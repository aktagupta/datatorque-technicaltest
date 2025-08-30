namespace WeatherApi.Models;

public enum SimpleCondition { Sunny, Windy, Rainy, Snowing }

/// <summary>
/// What our API returns to clients (stable, minimal).
/// </summary>
public sealed class WeatherResult
{
    public double TemperatureC { get; init; }
    public double WindKph      { get; init; }
    public SimpleCondition Condition { get; init; }
    public string Recommendation { get; init; } = "";
}
