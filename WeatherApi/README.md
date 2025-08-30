# WeatherApi (DataTorque technical test) — .NET 8

Small weather-checking API that returns current conditions + a clothing recommendation.
- **Endpoint:** `GET /weather?lat={number}&lon={number}`
- **Data source:** OpenWeatherMap (free tier)
- **Simulated instability:** every 5th request returns **503 Service Unavailable**

## Quick start

```bash
# prerequisites: .NET 8 SDK
# inside solution root
dotnet restore
dotnet build

# set your OWM key (choose one)
# A) user-secrets (local only, recommended)
cd WeatherApi
dotnet user-secrets init
dotnet user-secrets set "OpenWeather:ApiKey" "YOUR_OPENWEATHER_API_KEY"

# B) environment variable (Windows example)
# setx OWM_API_KEY "YOUR_OPENWEATHER_API_KEY"  (restart terminal)

# run
dotnet run --project WeatherApi

# test
dotnet test
