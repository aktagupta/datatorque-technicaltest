namespace WeatherApi.Options;

public sealed class OpenWeatherOptions
{
    public string BaseUrl { get; set; } = "https://api.openweathermap.org/data/2.5/";
    public string ApiKey  { get; set; } = ""; // prefer to keep empty in appsettings and supply via env var
}
