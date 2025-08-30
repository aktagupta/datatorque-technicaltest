using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using WeatherApi.External;
using WeatherApi.Models;
using WeatherApi.Services;
using Xunit;

namespace WeatherApi.Tests;

// Tiny fake that lets us feed a prebuilt OWM payload to the service
file sealed class FakeOwm : IOpenWeatherClient
{
    private readonly OpenWeatherResponse _response;
    public FakeOwm(OpenWeatherResponse response) => _response = response;
    public Task<OpenWeatherResponse?> GetCurrentAsync(double lat, double lon, CancellationToken ct)
        => Task.FromResult<OpenWeatherResponse?>(_response);
}

public class WeatherServiceTests
{
    private static OpenWeatherResponse Owm(double tempC, double windMs, string main)
        => new()
        {
            Main = new MainBlock { TempC = tempC },
            Wind = new WindBlock { SpeedMs = windMs },
            Weather = new() { new WeatherItem { Main = main } }
        };

    [Fact]
    public async Task Recommends_swim_when_temp_gt_25()
    {
        var svc = new WeatherService(new FakeOwm(Owm(26, 2, "Clear")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("It’s a great day for a swim");
        r.Condition.Should().Be(SimpleCondition.Sunny);
    }

    [Fact]
    public async Task Recommends_coat_when_cold_and_raining()
    {
        var svc = new WeatherService(new FakeOwm(Owm(12, 2, "Rain")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don't forget to bring a coat");
        r.Condition.Should().Be(SimpleCondition.Rainy);
    }

    [Fact]
    public async Task Recommends_umbrella_when_raining_and_not_cold()
    {
        var svc = new WeatherService(new FakeOwm(Owm(17, 2, "Rain")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don’t forget the umbrella");
        r.Condition.Should().Be(SimpleCondition.Rainy);
    }

    [Fact]
    public async Task Recommends_hat_when_sunny()
    {
        var svc = new WeatherService(new FakeOwm(Owm(20, 2, "Clear")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don't forget to bring a hat");
        r.Condition.Should().Be(SimpleCondition.Sunny);
    }

    [Fact]
    public async Task Maps_to_windy_when_wind_over_30_kph()
    {
        // 30 kph ≈ 8.33 m/s; use 9 m/s
        var svc = new WeatherService(new FakeOwm(Owm(18, 9, "Clouds")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Condition.Should().Be(SimpleCondition.Windy);
    }


    [Fact]
    public async Task Sunny_and_mild_returns_hat()
    {
        var svc = new WeatherService(new FakeOwm(Owm(20, 2, "Clear")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Condition.Should().Be(SimpleCondition.Sunny);
        r.Recommendation.Should().Be("Don't forget to bring a hat");
    }

    [Fact]
    public async Task Above_25C_returns_swim()
    {
        var svc = new WeatherService(new FakeOwm(Owm(26, 1, "Clouds")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("It’s a great day for a swim");
    }

    [Fact]
    public async Task Below_15C_and_raining_returns_coat()
    {
        var svc = new WeatherService(new FakeOwm(Owm(12, 2, "Rain")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don't forget to bring a coat");
    }

    [Fact]
    public async Task Below_15C_and_snowing_returns_coat()
    {
        var svc = new WeatherService(new FakeOwm(Owm(0, 1, "Snow")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don't forget to bring a coat");
    }

    [Fact]
    public async Task Raining_and_not_cold_returns_umbrella()
    {
        var svc = new WeatherService(new FakeOwm(Owm(17, 2, "Rain")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don’t forget the umbrella");
        r.Condition.Should().Be(SimpleCondition.Rainy);
    }

    [Fact]
    public async Task Wind_over_30kph_maps_to_windy()
    {
        // 30 kph ≈ 8.33 m/s → use 9 m/s
        var svc = new WeatherService(new FakeOwm(Owm(18, 9, "Clouds")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Condition.Should().Be(SimpleCondition.Windy);
    }

    // ----- Boundaries (exact values) -----

    [Fact]
    public async Task Temp_exactly_25_is_not_swim()
    {
        var svc = new WeatherService(new FakeOwm(Owm(25.0, 1, "Clear")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().NotBe("It’s a great day for a swim");
    }

    [Fact]
    public async Task Temp_just_over_25_is_swim()
    {
        var svc = new WeatherService(new FakeOwm(Owm(25.1, 1, "Clouds")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("It’s a great day for a swim");
    }

    [Fact]
    public async Task Temp_exactly_15_with_rain_is_umbrella_not_coat()
    {
        var svc = new WeatherService(new FakeOwm(Owm(15.0, 1, "Rain")));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Recommendation.Should().Be("Don’t forget the umbrella");
    }

    [Theory]
    [InlineData("Drizzle")]
    [InlineData("Thunderstorm")]
    [InlineData("Rain")]
    public async Task Rain_variants_map_to_Rainy(string main)
    {
        var svc = new WeatherService(new FakeOwm(Owm(18, 2, main)));
        var r = await svc.GetAsync(0, 0, CancellationToken.None);
        r!.Condition.Should().Be(SimpleCondition.Rainy);
    }
    
}
