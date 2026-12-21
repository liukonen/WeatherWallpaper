using System.Runtime.Serialization;
using WeatherDesktop.App.Services.External.OpenWeather.Objects;
using WeatherDesktop.App.Services.External.SunRiseSet;
using WeatherDesktop.Infrastructure.Services;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class JsonHandlerTests
    {
        [Fact]
        public void Deserialize_MapsNamedJsonMembersToTypedDto()
        {
            const string json = "{\"coord\":{\"lon\":-94.39,\"lat\":34.39},\"weather\":[{\"id\":800}]}";

            var result = JsonHandler.Deserialize<JsonEnvelope>(json);

            Assert.Equal(-94.39, result.Coord.Lon, 2);
            Assert.Equal(34.39, result.Coord.Lat, 2);
            Assert.Equal(800, result.Weather[0].Id);
        }

        [Fact]
        public void Deserialize_MapsOpenWeatherPayloadToProductionDto()
        {
            const string json = "{\"coord\":{\"lon\":-94.39,\"lat\":34.39},\"sys\":{\"sunrise\":123,\"sunset\":456},\"weather\":[{\"id\":500,\"description\":\"light rain\"}],\"main\":{\"temp\":68.5,\"temp_min\":64.0,\"temp_max\":72.0}}";

            var result = JsonHandler.Deserialize<OpenWeatherMapObject>(json);

            Assert.Equal(-94.39, result.Coord.Lon, 2);
            Assert.Equal(34.39, result.Coord.Lat, 2);
            Assert.Equal(123, result.Sys.Sunrise);
            Assert.Equal(456, result.Sys.Sunset);
            Assert.Equal(500, result.Weather[0].Id);
            Assert.Equal("light rain", result.Weather[0].Description);
            Assert.Equal(68.5, result.Main.Temp, 1);
        }

        [Fact]
        public void DeserializeObject_ReadsNestedDictionaryAndArrayValues()
        {
            const string json = "{\"properties\":{\"periods\":[{\"temperature\":72,\"shortForecast\":\"Sunny\"}]}}";

            var result = JsonHandler.DeserializeObject(json);
            var properties = JsonHandler.GetObject(result, "properties");
            var period = JsonHandler.GetFirst(properties, "periods") as System.Collections.Generic.IDictionary<string, object>;

            Assert.NotNull(period);
            Assert.Equal(72, JsonHandler.GetValue<int>(period, "temperature"));
            Assert.Equal("Sunny", JsonHandler.GetValue<string>(period, "shortForecast"));
        }

        [Fact]
        public void Deserialize_MapsSunriseApiPayloadToProductionDto()
        {
            const string json = "{\"results\":{\"sunrise\":\"2026-01-01T07:00:00+00:00\",\"sunset\":\"2026-01-01T17:00:00+00:00\",\"solar_noon\":\"2026-01-01T12:00:00+00:00\",\"day_length\":\"36000\"},\"status\":\"OK\"}";

            var result = JsonHandler.Deserialize<SunRiseSetObject>(json);

            Assert.Equal("OK", result.Status);
            Assert.Equal("2026-01-01T07:00:00+00:00", result.Results.Sunrise);
            Assert.Equal("36000", result.Results.Day_length);
        }

        [Fact]
        public void Deserialize_RejectsNullInput()
        {
            Assert.Throws<System.ArgumentNullException>(() => JsonHandler.Deserialize<JsonEnvelope>(null));
        }

        [Fact]
        public void DeserializeObject_RejectsNullInput()
        {
            Assert.Throws<System.ArgumentNullException>(() => JsonHandler.DeserializeObject(null));
        }
    }

    [DataContract]
    public class JsonEnvelope
    {
        [DataMember(Name = "coord")]
        public JsonCoordinate Coord { get; set; }

        [DataMember(Name = "weather")]
        public JsonWeather[] Weather { get; set; }
    }

    [DataContract]
    public class JsonCoordinate
    {
        [DataMember(Name = "lon")]
        public double Lon { get; set; }

        [DataMember(Name = "lat")]
        public double Lat { get; set; }
    }

    [DataContract]
    public class JsonWeather
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }
    }
}
