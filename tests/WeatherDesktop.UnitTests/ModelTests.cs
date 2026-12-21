using System;
using WeatherDesktop.App.Models;
using WeatherDesktop.Domain.Shared;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class ModelTests
    {
        [Fact]
        public void WeatherResponse_HasDefaultValuesAndSupportsFieldUpdates()
        {
            var response = new WeatherResponse();

            Assert.Equal(0, response.Temp);
            Assert.Null(response.ForcastDescription);

            response.WType = SharedObjects.WeatherTypes.Clear;
            response.Temp = 73;
            response.ForcastDescription = "Clear skies";

            Assert.Equal(SharedObjects.WeatherTypes.Clear, response.WType);
            Assert.Equal(73, response.Temp);
            Assert.Equal("Clear skies", response.ForcastDescription);
        }

        [Fact]
        public void SunRiseSetResponse_SupportsAllResponseFields()
        {
            var sunrise = new DateTime(2026, 1, 1, 7, 0, 0);
            var sunset = new DateTime(2026, 1, 1, 17, 0, 0);
            var response = new SunRiseSetResponse
            {
                SunRise = sunrise,
                SunSet = sunset,
                SolarNoon = sunrise.AddHours(5),
                Status = "OK"
            };

            Assert.Equal(sunrise, response.SunRise);
            Assert.Equal(sunset, response.SunSet);
            Assert.Equal(sunrise.AddHours(5), response.SolarNoon);
            Assert.Equal("OK", response.Status);
        }

        [Fact]
        public void WeatherTypes_ContainsTheExpectedConditions()
        {
            var names = Enum.GetNames(typeof(SharedObjects.WeatherTypes));

            Assert.Contains("Clear", names);
            Assert.Contains("Rain", names);
            Assert.Contains("Snow", names);
            Assert.Equal(13, names.Length);
        }
    }
}
