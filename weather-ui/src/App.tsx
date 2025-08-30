import { useEffect, useMemo, useState } from "react";
import { getWeather, type WeatherResult } from "./lib/api";
import { Field } from "./components/Field";
import { IconFor } from "./components/IconFor";
import { MapPin, Thermometer, Gauge, Loader2, RefreshCcw } from "lucide-react";

type State = { loading: boolean; error?: string; data?: WeatherResult };

export default function App() {
  const [lat, setLat] = useState<string>("-41.2866");  // Wellington defaults
  const [lon, setLon] = useState<string>("174.7756");
  const [state, setState] = useState<State>({ loading: false });
  const canFetch = useMemo(() => validLat(lat) && validLon(lon), [lat, lon]);

  useEffect(() => {
    // try geolocation once for convenience (best-effort)
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setLat(pos.coords.latitude.toFixed(6));
        setLon(pos.coords.longitude.toFixed(6));
      },
      () => {}
    );
  }, []);

  async function onFetch() {
    if (!canFetch || state.loading) return;
    setState({ loading: true });
    try {
      const data = await getWeather(Number(lat), Number(lon));
      setState({ loading: false, data });
    } catch (err: any) {
      setState({ loading: false, error: String(err?.message || err) });
    }
  }

  return (
    <div className="min-h-screen bg-gradient-to-b from-sky-50 to-slate-100">
      <div className="mx-auto max-w-3xl px-6 py-10">
        <header className="mb-8">
          <h1 className="text-3xl font-bold tracking-tight text-slate-900">Wellington Weather</h1>
          <p className="text-slate-600">Quick check the weather and what to wear.</p>
        </header>

        <div className="grid gap-4 sm:grid-cols-[1fr_1fr_auto]">
          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700">Latitude</label>
            <Field
              aria-label="Latitude"
              inputMode="decimal"
              placeholder="-41.2866"
              value={lat}
              onChange={(e) => setLat((e.target as HTMLInputElement).value)}
            />
          </div>
          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700">Longitude</label>
            <Field
              aria-label="Longitude"
              inputMode="decimal"
              placeholder="174.7756"
              value={lon}
              onChange={(e) => setLon((e.target as HTMLInputElement).value)}
            />
          </div>
          <div className="flex items-end">
            <button
              onClick={onFetch}
              disabled={!canFetch || state.loading}
              className={`w-full sm:w-auto rounded-xl px-5 py-3 font-medium shadow-soft transition
                ${!canFetch || state.loading
                  ? "bg-slate-300 text-slate-600 cursor-not-allowed"
                  : "bg-sky-600 text-white hover:bg-sky-700"}`}
            >
              {state.loading ? <span className="inline-flex items-center gap-2"><Loader2 className="h-4 w-4 animate-spin" /> Fetching…</span> : "Check Weather"}
            </button>
          </div>
        </div>

        {/* status / error */}
        {state.error && (
          <div className="mt-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-rose-700">
            {state.error.includes("503")
              ? <>Service is briefly unavailable (simulated every 5th call). Please <strong>try again</strong>.</>
              : state.error}
            <div className="mt-2">
              <button
                onClick={onFetch}
                className="inline-flex items-center gap-2 rounded-lg bg-rose-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-rose-700"
              >
                <RefreshCcw className="h-4 w-4" /> Retry
              </button>
            </div>
          </div>
        )}

        {/* result card */}
        {state.data && (
          <div className="mt-6 rounded-2xl bg-white p-6 shadow-soft">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-3">
                <div className="rounded-xl bg-sky-100 p-3 text-sky-700">
                  <IconFor condition={state.data.condition} className="h-7 w-7" />
                </div>
                <div>
                  <div className="text-sm text-slate-500 inline-flex items-center gap-1">
                    <MapPin className="h-4 w-4" />
                    <span>{Number(lat).toFixed(4)}, {Number(lon).toFixed(4)}</span>
                  </div>
                  <h2 className="text-xl font-semibold text-slate-900">
                    {state.data.condition}
                  </h2>
                </div>
              </div>
              <div className="text-right">
                <div className="text-3xl font-bold">{state.data.temperatureC.toFixed(1)}°C</div>
                <div className="mt-1 inline-flex items-center gap-1 text-sm text-slate-600">
                  <Gauge className="h-4 w-4" /> {state.data.windKph.toFixed(1)} km/h
                </div>
              </div>
            </div>

            <div className="mt-4 rounded-xl bg-slate-50 px-4 py-3 text-slate-800">
              <div className="inline-flex items-center gap-2 text-slate-900">
                <Thermometer className="h-4 w-4" />
                <span className="font-medium">Recommendation</span>
              </div>
              <p className="mt-1 text-slate-700">{state.data.recommendation}</p>
            </div>
          </div>
        )}

        {/* empty state */}
        {!state.data && !state.error && !state.loading && (
          <div className="mt-8 rounded-2xl border border-slate-200 bg-white p-8 text-center text-slate-600 shadow-soft">
            Enter coordinates and click <strong>Check Weather</strong>.
          </div>
        )}
      </div>

      <footer className="py-8 text-center text-sm text-slate-500">
        Built with React + Vite + Tailwind. Calls your .NET 8 API at <code>/weather</code>.
      </footer>
    </div>
  );
}

function validLat(v: string) {
  const n = Number(v);
  return Number.isFinite(n) && n >= -90 && n <= 90;
}
function validLon(v: string) {
  const n = Number(v);
  return Number.isFinite(n) && n >= -180 && n <= 180;
}
