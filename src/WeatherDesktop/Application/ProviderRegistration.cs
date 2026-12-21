using System;

namespace WeatherDesktop.App
{
    /// <summary>Explicit registration for a built-in service provider.</summary>
    internal sealed class ProviderRegistration<T>
    {
        internal ProviderRegistration(string name, Type implementationType, Func<T> create)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A provider name is required.", nameof(name));
            if (implementationType == null) throw new ArgumentNullException(nameof(implementationType));
            if (!typeof(T).IsAssignableFrom(implementationType))
                throw new ArgumentException("The implementation type must implement the provider contract.", nameof(implementationType));
            Name = name;
            ImplementationType = implementationType;
            Create = create ?? throw new ArgumentNullException(nameof(create));
        }

        internal string Name { get; }
        internal Type ImplementationType { get; }
        internal Func<T> Create { get; }
    }
}
