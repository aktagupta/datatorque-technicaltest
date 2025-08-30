using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using WeatherApi.Options;

namespace WeatherApi.External;

/// <summary>
/// Thin, testable wrapper around OpenWeatherMap.
/// Keeps HTTP details here so controllers/services stay clean.
/// </summary>
/// 

public interface IOpenWeatherClient
{
    Task<OpenWeatherResponse?> GetCurrentAsync(double lat, double lon, CancellationToken ct);
}

public sealed class OpenWeatherClient : IOpenWeatherClient
{
    private readonly HttpClient _http;
    private readonly OpenWeatherOptions _opt;

    public OpenWeatherClient(HttpClient http, IOptions<OpenWeatherOptions> opt)
    {
        _http = http;
        _opt = opt.Value;
    }

    /// <summary>
    /// Calls current weather endpoint using metric units.
    /// Returns null if upstream fails (caller decides HTTP response).
    /// </summary>
    public async Task<OpenWeatherResponse?> GetCurrentAsync(double lat, double lon, CancellationToken ct)
    {
        // wind is returned as m/s; we’ll convert to km/h in the service (×3.6)
        var url = $"weather?lat={lat}&lon={lon}&units=metric&appid={_opt.ApiKey}";
        using var res = await _http.GetAsync(url, ct);
        if (!res.IsSuccessStatusCode) return null;

        return await res.Content.ReadFromJsonAsync<OpenWeatherResponse>(cancellationToken: ct);
    }
}

// ----------- Minimal DTOs with only fields we need -----------
public sealed class OpenWeatherResponse
{
    [JsonPropertyName("weather")] public List<WeatherItem> Weather { get; set; } = new();
    [JsonPropertyName("main")]    public MainBlock Main { get; set; } = new();
    [JsonPropertyName("wind")]    public WindBlock Wind { get; set; } = new();
}

public sealed class WeatherItem
{
    [JsonPropertyName("main")] public string? Main { get; set; } // e.g., "Clear", "Rain", "Snow"
}

public sealed class MainBlock
{
    [JsonPropertyName("temp")] public double TempC { get; set; } // already in Celsius (units=metric)
}

public sealed class WindBlock
{
    [JsonPropertyName("speed")] public double SpeedMs { get; set; } // m/s (convert to km/h)
}
