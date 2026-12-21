using WeatherDesktop.Infrastructure.Services;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class IpLocationTests
    {
        [Fact]
        public void ParsesValidCoordinatesFromTheIpLocationResponse()
        {
            const string json = "{\"latitude\":37.386,\"longitude\":-122.0838,\"city\":\"Mountain View\",\"country_code\":\"US\"}";

            Assert.True(IpLocationLookup.TryParseCoordinates(json, out var latitude, out var longitude));
            Assert.Equal(37.386, latitude, 3);
            Assert.Equal(-122.0838, longitude, 4);
        }

        [Fact]
        public void ParsesCityAlongsideCoordinatesFromIpLocationResponse()
        {
            const string json = "{\"latitude\":37.386,\"longitude\":-122.0838,\"city\":\"Mountain View\"}";

            Assert.True(IpLocationLookup.TryParseLocation(json, out var latitude, out var longitude, out var city));

            Assert.Equal("Mountain View", city);
            Assert.Equal(37.386, latitude, 3);
            Assert.Equal(-122.0838, longitude, 4);
        }

        [Fact]
        public void RejectsApiErrorResponses()
        {
            const string json = "{\"error\":true,\"reason\":\"RateLimited\"}";

            Assert.False(IpLocationLookup.TryParseCoordinates(json, out _, out _));
        }

        [Fact]
        public void RejectsCoordinatesOutsideValidRanges()
        {
            const string json = "{\"latitude\":91,\"longitude\":-122}";

            Assert.False(IpLocationLookup.TryParseCoordinates(json, out _, out _));
        }
    }
}
