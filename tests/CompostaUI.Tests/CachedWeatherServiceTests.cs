using Composta.Interfaces;
using Composta.Models;
using Composta.Services;

namespace Composta.UITests
{
    public class CachedWeatherServiceTests
    {
        private DateTime _now = new DateTime(2026, 11, 29, 10, 0, 0);

        [Fact]
        public void CurrentWeather_IsFetchedOncePerLocationWithinLifetime()
        {
            CountingWeatherService inner = new CountingWeatherService();
            CachedWeatherService cached = new CachedWeatherService(inner, TimeSpan.FromMinutes(10), () => _now);

            WeatherData first = cached.GetCurrentWeather("Yogyakarta");
            _now = _now.AddMinutes(9);
            WeatherData second = cached.GetCurrentWeather("  yogyakarta ");

            Assert.Same(first, second);
            Assert.Equal(1, inner.CurrentCalls);
        }

        [Fact]
        public void CurrentWeather_IsRefetchedAfterLifetimeAndPerLocation()
        {
            CountingWeatherService inner = new CountingWeatherService();
            CachedWeatherService cached = new CachedWeatherService(inner, TimeSpan.FromMinutes(10), () => _now);

            cached.GetCurrentWeather("Yogyakarta");
            cached.GetCurrentWeather("Bandung");
            _now = _now.AddMinutes(10);
            cached.GetCurrentWeather("Yogyakarta");

            Assert.Equal(3, inner.CurrentCalls);
        }

        [Fact]
        public void Forecast_IsCachedPerLocationAndDays_AndReturnsCopy()
        {
            CountingWeatherService inner = new CountingWeatherService();
            CachedWeatherService cached = new CachedWeatherService(inner, TimeSpan.FromMinutes(10), () => _now);

            List<WeatherData> first = cached.GetForecast("Yogyakarta", 5);
            first.Clear();
            List<WeatherData> second = cached.GetForecast("Yogyakarta", 5);
            cached.GetForecast("Yogyakarta", 3);

            Assert.Equal(5, second.Count);
            Assert.Equal(2, inner.ForecastCalls);
        }

        [Fact]
        public void Failure_IsNotCached()
        {
            CountingWeatherService inner = new CountingWeatherService { Fail = true };
            CachedWeatherService cached = new CachedWeatherService(inner, TimeSpan.FromMinutes(10), () => _now);

            Assert.Throws<HttpRequestException>(() => cached.GetCurrentWeather("Yogyakarta"));
            inner.Fail = false;
            cached.GetCurrentWeather("Yogyakarta");
            cached.GetCurrentWeather("Yogyakarta");

            Assert.Equal(2, inner.CurrentCalls);
        }

        private sealed class CountingWeatherService : IWeatherService
        {
            public int CurrentCalls { get; private set; }
            public int ForecastCalls { get; private set; }
            public bool Fail { get; set; }

            public WeatherData GetCurrentWeather(string loc)
            {
                CurrentCalls++;
                if (Fail) throw new HttpRequestException("gagal");
                return new WeatherData(30, 70, 0, "Clouds", DateTime.Now);
            }

            public List<WeatherData> GetForecast(string loc, int days)
            {
                ForecastCalls++;
                return Enumerable.Range(0, days).Select(_ => new WeatherData(30, 70, 0, "Clouds", DateTime.Now)).ToList();
            }
        }
    }
}
