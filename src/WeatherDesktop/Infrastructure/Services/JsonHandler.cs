using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WeatherDesktop.Infrastructure.Services
{
    /// <summary>Small .NET Framework JSON deserialization helper for the service DTOs.</summary>
    public static class JsonHandler
    {
        public static T Deserialize<T>(string json)
        {
            if (json == null) throw new System.ArgumentNullException(nameof(json));

            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(T));
                return (T)serializer.ReadObject(stream);
            }
        }

        public static System.Collections.Generic.IDictionary<string, object> DeserializeObject(string json)
        {
            if (json == null) throw new System.ArgumentNullException(nameof(json));

            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
            var value = serializer.DeserializeObject(json) as System.Collections.Generic.IDictionary<string, object>;
            if (value == null) throw new System.Runtime.Serialization.SerializationException("Expected a JSON object.");
            return value;
        }

        public static System.Collections.Generic.IDictionary<string, object> GetObject(
            System.Collections.Generic.IDictionary<string, object> parent, string propertyName)
        {
            if (parent == null) throw new System.ArgumentNullException(nameof(parent));
            var value = parent[propertyName] as System.Collections.Generic.IDictionary<string, object>;
            if (value == null) throw new System.Runtime.Serialization.SerializationException("Expected object property: " + propertyName);
            return value;
        }

        public static object GetFirst(System.Collections.Generic.IDictionary<string, object> parent, string propertyName)
        {
            if (parent == null) throw new System.ArgumentNullException(nameof(parent));
            var values = parent[propertyName] as System.Collections.IList;
            if (values == null || values.Count == 0)
                throw new System.Runtime.Serialization.SerializationException("Expected non-empty array property: " + propertyName);
            return values[0];
        }

        public static T GetValue<T>(System.Collections.Generic.IDictionary<string, object> parent, string propertyName)
        {
            if (parent == null) throw new System.ArgumentNullException(nameof(parent));
            var value = parent[propertyName];
            if (value is T) return (T)value;
            return (T)System.Convert.ChangeType(value, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
