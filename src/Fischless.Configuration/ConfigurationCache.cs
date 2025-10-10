using System;
using System.Collections.Concurrent;

namespace Fischless.Configuration;

/// <summary>
/// A thread-safe in-memory cache for configuration values.
/// Inherits from <see cref="ConcurrentDictionary{TKey,TValue}"/> using string keys
/// and arbitrary object values. Values are stored under the configuration
/// definition name and may be converted back to the requested type on read.
/// </summary>
public sealed class ConfigurationCache : ConcurrentDictionary<string, object?>
{
    /// <summary>
    /// Retrieve a value from the cache for the given configuration definition.
    /// If the key does not exist the definition's default value is stored and returned.
    /// If the stored value is not of the requested type, the definition's converter
    /// is used (if provided) to convert the stored object to the requested type.
    /// </summary>
    /// <typeparam name="T">The expected type of the configuration value.</typeparam>
    /// <param name="definition">The configuration definition describing the key and default.</param>
    /// <returns>The cached value converted to <typeparamref name="T"/> or the default value.</returns>
    public T Get<T>(ConfigurationDefinition<T> definition)
    {
        string key = definition.Name;
        T defaultValue = definition.DefaultValue;
        Func<object, T>? converter = definition.Converter;

        if (!TryGetValue(key, out object? value))
        {
            // Key missing: initialize with default value and return it.
            this[key] = defaultValue;
            return defaultValue;
        }
        else
        {
            // If stored value already matches the requested type, return it directly.
            if (value is T tValue)
            {
                return tValue;
            }
            else
            {
                // Otherwise, attempt conversion either via provided converter or direct cast.
                if (converter is null)
                {
                    return (T)value!;
                }
                else
                {
                    return converter.Invoke(value!);
                }
            }
        }
    }

    /// <summary>
    /// Store a value in the cache for the given configuration definition.
    /// The value is stored under the definition's Name.
    /// </summary>
    /// <typeparam name="T">The declared type for the configuration definition.</typeparam>
    /// <param name="definition">The configuration definition whose Name is used as key.</param>
    /// <param name="value">The value to store (may be null).</param>
    public void Set<T>(ConfigurationDefinition<T> definition, object? value)
    {
        string key = definition.Name;
        this[key] = value;
    }
}
