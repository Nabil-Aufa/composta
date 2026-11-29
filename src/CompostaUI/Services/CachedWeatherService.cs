using Composta.Interfaces;
using Composta.Models;

namespace Composta.Services
{
    public class CachedWeatherService : IWeatherService
    {
        public static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(10);

        private readonly IWeatherService _inner;
        private readonly TimeSpan _lifetime;
        private readonly Func<DateTime> _now;
        private readonly object _lock = new object();
        private readonly Dictionary<string, (DateTime StoredAt, WeatherData Weather)> _current = new();
        private readonly Dictionary<string, (DateTime StoredAt, List<WeatherData> Forecast)> _forecasts = new();

        public CachedWeatherService(IWeatherService inner, TimeSpan? lifetime = null, Func<DateTime>? now = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _lifetime = lifetime ?? DefaultLifetime;
            _now = now ?? (() => DateTime.UtcNow);
        }

        public IWeatherService Inner => _inner;

        public WeatherData GetCurrentWeather(string loc)
        {
            string key = NormalizeLocation(loc);
            lock (_lock)
            {
                if (_current.TryGetValue(key, out var cached) && IsFresh(cached.StoredAt))
                {
                    return cached.Weather;
                }
            }

            WeatherData weather = _inner.GetCurrentWeather(loc);
            lock (_lock)
            {
                _current[key] = (_now(), weather);
            }
            return weather;
        }

        public List<WeatherData> GetForecast(string loc, int days)
        {
            string key = NormalizeLocation(loc) + "|" + days;
            lock (_lock)
            {
                if (_forecasts.TryGetValue(key, out var cached) && IsFresh(cached.StoredAt))
                {
                    return cached.Forecast.ToList();
                }
            }

            List<WeatherData> forecast = _inner.GetForecast(loc, days);
            lock (_lock)
            {
                _forecasts[key] = (_now(), forecast.ToList());
            }
            return forecast;
        }

        private bool IsFresh(DateTime storedAt)
        {
            return _now() - storedAt < _lifetime;
        }

        private static string NormalizeLocation(string? loc)
        {
            return (loc ?? string.Empty).Trim().ToLowerInvariant();
        }
    }
}
