using System;

namespace Fischless.Configuration;

/// <summary>
/// Represents a typed configuration definition.
/// A definition encapsulates the configuration key (Name), a default value
/// and an optional converter to transform stored objects into the declared type.
/// </summary>
/// <typeparam name="T">The declared type of the configuration value.</typeparam>
public sealed class ConfigurationDefinition<T>
{
    /// <summary>
    /// Internal convenience accessor to the global <see cref="ConfigurationCache"/> instance.
    /// </summary>
    internal static ConfigurationCache Cache => ConfigurationManager.Cache;

    /// <summary>
    /// The unique name/key for this configuration definition.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The default value returned when no value is present in the cache.
    /// </summary>
    public T DefaultValue { get; }

    /// <summary>
    /// Optional converter that transforms a stored object into <typeparamref name="T"/>.
    /// If null, a default converter will be used when available.
    /// </summary>
    public Func<object, T>? Converter { get; }

    /// <summary>
    /// Create a new configuration definition.
    /// </summary>
    /// <param name="name">Unique name/key for the setting.</param>
    /// <param name="defaultValue">Default value returned when the key is missing.</param>
    /// <param name="converter">Optional converter to convert stored objects to <typeparamref name="T"/>.</param>
    public ConfigurationDefinition(string name, T defaultValue, Func<object, T>? converter = null)
    {
        Name = name;
        DefaultValue = defaultValue;
        Converter = converter ?? DefaultConverter!;
    }

    /// <summary>
    /// A generic fallback converter that attempts to round-trip the object through
    /// the configured <see cref="IConfigurationSerializer"/>. If serialization fails,
    /// it tries to create a default instance of <typeparamref name="T"/>.
    /// </summary>
    /// <param name="value">The stored object to convert.</param>
    /// <returns>An instance of <typeparamref name="T"/> or the type's default value.</returns>
    public static T? DefaultConverter(object value)
    {
        if (value is null) return default;
        try
        {
            // Try to serialize then deserialize the object to get a typed instance.
            return ConfigurationManager.ConfigurationSerializer.DeserializeObject<T>(ConfigurationManager.ConfigurationSerializer.SerializeObject(value));
        }
        catch
        {
            try
            {
                // Fall back to creating a new instance of T if possible.
                return (T?)typeof(T).Assembly.CreateInstance(typeof(T).FullName!);
            }
            catch
            {
                return default;
            }
        }
    }

    /// <summary>
    /// Get the current value from the global cache for this definition.
    /// </summary>
    /// <returns>The value stored for this definition or the default value.</returns>
    public T Get()
    {
        return Cache.Get(this);
    }

    /// <summary>
    /// Set the value for this definition in the global cache.
    /// </summary>
    /// <param name="value">The value to store.</param>
    public void Set(T value)
    {
        Cache.Set(this, value);
    }

    /// <summary>
    /// Implicit conversion that allows a definition to be read as its value type.
    /// Example: string lang = Configurations.Language;
    /// </summary>
    /// <param name="self">The configuration definition instance.</param>
    public static implicit operator T(ConfigurationDefinition<T> self)
    {
        return self.Get();
    }

    /// <summary>
    /// Write the current value back into the cache. Useful when the value was
    /// computed or mutated and needs to be relayed explicitly to the central cache.
    /// </summary>
    public void Relay()
    {
        Cache.Set(this, Get());
    }
}
