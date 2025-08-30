export type SimpleCondition = "Sunny" | "Windy" | "Rainy" | "Snowing";

export type WeatherResult = {
  temperatureC: number;
  windKph: number;
  condition: SimpleCondition;
  recommendation: string;
};

// Calls the proxy at /weather
export async function getWeather(lat: number, lon: number): Promise<WeatherResult> {
  const r = await fetch(`/Weather?lat=${lat}&lon=${lon}`);
  if (!r.ok) {
    // surface ProblemDetails nicely
    const pd = await r.json().catch(() => null);
    const msg = pd?.detail || pd?.title || `HTTP ${r.status}`;
    throw new Error(msg);
  }
  return r.json();
}
