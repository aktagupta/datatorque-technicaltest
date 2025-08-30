using System.Text.Json;
using Microsoft.Extensions.Options;
using WeatherApi.External;
using WeatherApi.Options;
using WeatherApi.Services;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Bind options (env var OWM_API_KEY overrides if set)
builder.Services.Configure<OpenWeatherOptions>(opt =>
{
    opt.BaseUrl = builder.Configuration["OpenWeather:BaseUrl"]
                  ?? "https://api.openweathermap.org/data/2.5/";
    opt.ApiKey  = builder.Configuration["OpenWeather:ApiKey"]
                  ?? Environment.GetEnvironmentVariable("OWM_API_KEY")
                  ?? "";
});

builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // camelCase + enums as strings ("Sunny", "Windy", ...)
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Consistent JSON behavior
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.PropertyNameCaseInsensitive = true;
     o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); // <-- add this
});

// Typed HttpClient that uses our bound options for BaseAddress
builder.Services.AddHttpClient<IOpenWeatherClient, OpenWeatherClient>((sp, client) =>
{
    var opt = sp.GetRequiredService<IOptions<OpenWeatherOptions>>().Value;
    client.BaseAddress = new Uri(opt.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// DI for business service
builder.Services.AddScoped<IWeatherService, WeatherService>();

// 5th request simulator (singleton so the counter persists across requests)
builder.Services.AddSingleton<IRequestGate, FifthRequestGate>();

var app = builder.Build();

app.UseCors("Dev"); 

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program { }