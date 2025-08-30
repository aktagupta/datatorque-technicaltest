using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WeatherApi.Models;
using WeatherApi.Services;
using Xunit;

namespace WeatherApi.Tests;

// Deterministic gate for tests (5th -> true)
file sealed class TestGate : IRequestGate
{
    private int _count;
    public bool IsFifth() => ++_count % 5 == 0;
}

// Simple stub service for the controller tests
file sealed class StubWeatherService : IWeatherService
{
    private readonly WeatherResult? _result;
    public StubWeatherService(WeatherResult? result) => _result = result;
    public Task<WeatherResult?> GetAsync(double lat, double lon, CancellationToken ct)
        => Task.FromResult(_result);
}

public class WeatherControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WeatherControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClientWith(
        IRequestGate gate,
        IWeatherService? svc = null)
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace gate as singleton (counter preserved across requests)
                services.AddSingleton<IRequestGate>(gate);

                // Replace WeatherService if provided; otherwise keep the real one
                if (svc is not null)
                {
                    var descriptor = services.Single(d => d.ServiceType == typeof(IWeatherService));
                    services.Remove(descriptor);
                    services.AddSingleton<IWeatherService>(svc);
                }
            });
        }).CreateClient();
    }

    [Fact]
    public async Task Returns_400_when_query_missing()
    {
        var client = CreateClientWith(new TestGate(), new StubWeatherService(new WeatherResult()));
        var res = await client.GetAsync("/weather?lat=-41.2"); // missing lon
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // NEW: validate missing lat also returns 400
    [Fact]
    public async Task Returns_400_when_lat_missing()
    {
        var client = CreateClientWith(new TestGate(), new StubWeatherService(new WeatherResult()));
        var res = await client.GetAsync("/weather?lon=174.7"); // missing lat
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // NEW: 200 OK shape + field assertions (works for numeric or string enum)
    [Fact]
    public async Task Returns_200_with_payload_fields_and_condition_value()
    {
        var expected = new WeatherResult
        {
            TemperatureC = 21,
            WindKph = 12.5,
            Condition = SimpleCondition.Sunny,
            Recommendation = "Don't forget to bring a hat"
        };

        var client = CreateClientWith(new TestGate(), new StubWeatherService(expected));
        var res = await client.GetAsync("/weather?lat=-41.2866&lon=174.7756");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.TryGetProperty("temperatureC", out var temp).Should().BeTrue();
        root.TryGetProperty("windKph", out var wind).Should().BeTrue();
        root.TryGetProperty("condition", out var cond).Should().BeTrue();
        root.TryGetProperty("recommendation", out var rec).Should().BeTrue();

        temp.ValueKind.Should().Be(JsonValueKind.Number);
        wind.ValueKind.Should().Be(JsonValueKind.Number);
        rec.ValueKind.Should().Be(JsonValueKind.String);

        temp.GetDouble().Should().BeApproximately(expected.TemperatureC, 0.0001);
        wind.GetDouble().Should().BeApproximately(expected.WindKph, 0.0001);
        rec.GetString().Should().Be(expected.Recommendation);

        // enum can be serialized as number (0..3) or string ("Sunny"|"Windy"|"Rainy"|"Snowing")
        if (cond.ValueKind == JsonValueKind.Number)
        {
            cond.GetInt32().Should().Be((int)SimpleCondition.Sunny);
        }
        else if (cond.ValueKind == JsonValueKind.String)
        {
            cond.GetString().Should().Be("Sunny");
        }
        else
        {
            false.Should().BeTrue("condition must be a number 0..3 or one of the expected strings");
        }
    }

    [Fact]
    public async Task Returns_502_when_upstream_fails()
    {
        var client = CreateClientWith(new TestGate(), new StubWeatherService(null)); // null -> service couldn't get data
        var res = await client.GetAsync("/weather?lat=-41.2866&lon=174.7756");
        res.StatusCode.Should().Be((HttpStatusCode)502);
    }

    [Fact]
    public async Task Returns_503_on_every_5th_call()
    {
        var client = CreateClientWith(new TestGate(), new StubWeatherService(new WeatherResult()));
        HttpStatusCode code = 0;
        for (int i = 1; i <= 5; i++)
        {
            var res = await client.GetAsync("/weather?lat=-41.2866&lon=174.7756");
            code = res.StatusCode;
        }
        code.Should().Be((HttpStatusCode)503);
    }
}
