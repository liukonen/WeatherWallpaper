using WeatherDesktop.App.Models;
using System;
using WeatherDesktop.Domain.Contracts;

namespace WeatherDesktop.App.Services.External.OpenWeather
{
    class OpenWeatherAPISRS : OpenWeatherApiBase, ISunRiseSetInterface
    {
        public override void Load()
        {
            if (string.IsNullOrWhiteSpace(APIKey)) EnterAPIKey();
            if (string.IsNullOrWhiteSpace(APIKey))
                throw new InvalidOperationException("An OpenWeatherMap API key is required.");
            Invoke();
        }

        public override ISharedResponse Invoke()
        {
            base.Invoke();
            return new SunRiseSetResponse()
            {
                SunRise = FromJsonTime(Response.Sys.Sunrise),
                SunSet = FromJsonTime(Response.Sys.Sunset),
                Status = Status
            };
        }
        private static DateTime FromJsonTime(Int64 JsonTime) => new DateTime(1970, 1, 1).AddSeconds(JsonTime).ToLocalTime();
    }
}
