using Microsoft.AspNetCore.Mvc;
using WeatherApi.Models;
using WeatherApi.Services;

namespace WeatherApi.Controllers;

[ApiController]
[Route("[controller]")] // -> /weather
public sealed class WeatherController : ControllerBase
{
    private readonly IWeatherService _svc;
    private readonly IRequestGate _gate;


    public WeatherController(IWeatherService svc, IRequestGate gate)
        {
            _svc = svc;
            _gate = gate;
        }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] double? lat, [FromQuery] double? lon, CancellationToken ct)
    {
        // Fail every 5th request to simulate upstream instability
        if (_gate.IsFifth())
            return Problem("Simulated upstream failure (every 5th request).", statusCode: 503);

        // Basic validation with clear ProblemDetails
        if (lat is null || lon is null)
            return Problem("Both 'lat' and 'lon' query parameters are required.", statusCode: 400);
        if (lat < -90 || lat > 90 || lon < -180 || lon > 180)
            return Problem("Latitude must be between -90 and 90; longitude between -180 and 180.", statusCode: 400);

        var result = await _svc.GetAsync(lat.Value, lon.Value, ct);
        if (result is null)
            return Problem("Upstream weather service failed.", statusCode: 502);

        return Ok(result); // { temperatureC, windKph, condition, recommendation }
    }
}
