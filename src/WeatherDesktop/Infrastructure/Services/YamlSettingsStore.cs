using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using YamlDotNet.Serialization;

namespace WeatherDesktop.Infrastructure.Services
{
    internal sealed class YamlSettingsStore
    {
        private readonly string _filePath;
        private readonly Func<IDictionary<string, string>> _legacySettings;
        private readonly object _sync = new object();
        private Dictionary<string, string> _settings;
        private bool _loaded;

        internal YamlSettingsStore(string filePath, Func<IDictionary<string, string>> legacySettings)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("A settings file path is required.", nameof(filePath));
            _filePath = filePath;
            _legacySettings = legacySettings ?? (() => new Dictionary<string, string>());
        }

        internal string Read(string key)
        {
            ValidateKey(key);
            lock (_sync)
            {
                EnsureLoaded();
                string value;
                return _settings.TryGetValue(key, out value) ? value : null;
            }
        }

        internal void Write(string key, string value)
        {
            ValidateKey(key);
            lock (_sync)
            {
                EnsureLoaded();
                var updated = CopySettings(_settings);
                updated[key] = value;
                Persist(updated);
                _settings = updated;
            }
        }

        internal void Remove(string key)
        {
            ValidateKey(key);
            lock (_sync)
            {
                EnsureLoaded();
                if (_settings.ContainsKey(key))
                {
                    var updated = CopySettings(_settings);
                    updated.Remove(key);
                    Persist(updated);
                    _settings = updated;
                }
            }
        }

        private void EnsureLoaded()
        {
            if (_loaded) return;

            if (File.Exists(_filePath))
            {
                try
                {
                    var deserializer = new DeserializerBuilder().Build();
                    var loaded = deserializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_filePath));
                _settings = CopySettings(loaded);
                }
                catch (YamlDotNet.Core.YamlException exception)
                {
                    throw new InvalidDataException("The YAML settings file is invalid: " + _filePath, exception);
                }
            }
            else
            {
                _settings = CopySettings(_legacySettings());
                if (_settings.Count > 0) Persist(_settings);
            }

            _loaded = true;
        }

        private void Persist(IDictionary<string, string> settings)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var serializer = new SerializerBuilder().Build();
            var yaml = serializer.Serialize(settings);
            var temporaryPath = _filePath + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, yaml, new UTF8Encoding(false));
                if (File.Exists(_filePath)) File.Replace(temporaryPath, _filePath, null);
                else File.Move(temporaryPath, _filePath);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        private static Dictionary<string, string> CopySettings(IDictionary<string, string> settings)
        {
            var copy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (settings != null)
            {
                foreach (var setting in settings) copy[setting.Key] = setting.Value;
            }
            return copy;
        }

        private static void ValidateKey(string key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
        }
    }
}
