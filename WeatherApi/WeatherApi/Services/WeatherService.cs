using WeatherApi.External;
using WeatherApi.Models;

namespace WeatherApi.Services;

/// <summary>
/// Business logic:
/// - maps OWM payload to our contract
/// - determines condition + recommendation
/// </summary>
public interface IWeatherService
{
    Task<WeatherResult?> GetAsync(double lat, double lon, CancellationToken ct);
}

public sealed class WeatherService : IWeatherService
{
    private readonly IOpenWeatherClient _client;

    // configurable threshold for "Windy"; Wellington is gusty :)
    private const double WindyThresholdKph = 30.0; // ≈ 8.3 m/s

    public WeatherService(IOpenWeatherClient client) => _client = client;

    public async Task<WeatherResult?> GetAsync(double lat, double lon, CancellationToken ct)
    {
        var owm = await _client.GetCurrentAsync(lat, lon, ct);
        if (owm is null) return null;

        var tempC   = owm.Main.TempC;
        var windKph = Math.Round(owm.Wind.SpeedMs * 3.6, 1);

        var cond = MapCondition(owm, windKph);
        var rec  = BuildRecommendation(cond, tempC);

        return new WeatherResult
        {
            TemperatureC = Math.Round(tempC, 1),
            WindKph      = windKph,
            Condition    = cond,
            Recommendation = rec
        };
    }

    private static SimpleCondition MapCondition(External.OpenWeatherResponse owm, double windKph)
    {
            var main = owm.Weather.FirstOrDefault()?.Main?.Trim() ?? "";

            bool isSnow  = string.Equals(main, "Snow", StringComparison.OrdinalIgnoreCase);
            bool isRain  = string.Equals(main, "Rain", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(main, "Drizzle", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(main, "Thunderstorm", StringComparison.OrdinalIgnoreCase);
            bool isClear = string.Equals(main, "Clear", StringComparison.OrdinalIgnoreCase);

            if (isSnow) return SimpleCondition.Snowing;
            if (isRain) return SimpleCondition.Rainy;

            // Treat strong wind as Windy even if it's clear
            if (windKph >= WindyThresholdKph) return SimpleCondition.Windy;

            if (isClear) return SimpleCondition.Sunny;

            // Keep the set simple; default to Sunny for the rest (e.g., Clouds)
            return SimpleCondition.Sunny;

    }

    // Priority: Swim > Coat > Umbrella > Hat > Default
    private static string BuildRecommendation(SimpleCondition cond, double tempC) =>
    // cold + wet
    (tempC < 15 && (cond == SimpleCondition.Rainy || cond == SimpleCondition.Snowing))
        ? "Don't forget to bring a coat"
    // any rain (not caught above)
    : cond == SimpleCondition.Rainy
        ? "Don’t forget the umbrella"
    // hot days
    : tempC > 25
        ? "It’s a great day for a swim"
    // clear & pleasant
    : cond == SimpleCondition.Sunny
        ? "Don't forget to bring a hat"
    // fallback
    : "Dress in layers";
}
