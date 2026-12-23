using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace WeatherWallpaper.Contracts.Domain
{
    public sealed class ThemeManifest
    {
        public ThemeManifest(string id, string displayName, IDictionary<ThemeSlotKey, string> slots,
            IDictionary<ThemeSlotKey, ThemeSlotKey[]>? fallbacks = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Theme id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Theme display name is required.", nameof(displayName));
            Id = id;
            DisplayName = displayName;
            Slots = new ReadOnlyDictionary<ThemeSlotKey, string>(new Dictionary<ThemeSlotKey, string>(slots ?? throw new ArgumentNullException(nameof(slots))));
            Fallbacks = new ReadOnlyDictionary<ThemeSlotKey, IReadOnlyList<ThemeSlotKey>>(
                (fallbacks ?? new Dictionary<ThemeSlotKey, ThemeSlotKey[]>())
                .ToDictionary(pair => pair.Key, pair => (IReadOnlyList<ThemeSlotKey>)Array.AsReadOnly(pair.Value.ToArray())));
        }

        public string Id { get; }
        public string DisplayName { get; }
        public IReadOnlyDictionary<ThemeSlotKey, string> Slots { get; }
        public IReadOnlyDictionary<ThemeSlotKey, IReadOnlyList<ThemeSlotKey>> Fallbacks { get; }
    }
}
