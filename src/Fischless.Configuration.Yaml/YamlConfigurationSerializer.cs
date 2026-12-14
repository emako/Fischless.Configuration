using System;
using System.Diagnostics;
using YamlDotNet.Serialization;

#pragma warning disable IDE0130 // Namespace does not match folder structure

// The `Fischless.Configuration` extension library keep consistent namespace
namespace Fischless.Configuration;

#pragma warning restore IDE0130 // Namespace does not match folder structure

/// <summary>
/// YAML serializer implementation using YamlDotNet.
/// </summary>
public class YamlConfigurationSerializer : IConfigurationSerializer
{
    /// <summary>
    /// Lazy-initialized YAML serializer instance.
    /// </summary>
    public Lazy<ISerializer> Serializer { get; protected private set; }
        = new(() => new Serializer());

    /// <summary>
    /// Lazy-initialized YAML deserializer instance.
    /// </summary>
    public Lazy<IDeserializer> Deserializer { get; protected private set; }
        = new(() => new DeserializerBuilder().IgnoreUnmatchedProperties().Build());

    /// <inheritdoc />
    public string SerializeObject<T>(T? obj)
    {
        return Serializer.Value.Serialize(obj);
    }

    /// <inheritdoc />
    public T? DeserializeObject<T>(string input)
    {
        return Deserializer.Value.Deserialize<T>(input);
    }

    /// <inheritdoc />
    public bool SerializeFile<T>(string fileName, T? obj)
    {
        try
        {
            return ConfigurationFileIO.WriteAllTextAtomic(fileName, SerializeObject(obj));
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] SerializeFile failed, detail: {e}.");
            return false;
        }
    }

    /// <inheritdoc />
    public T? DeserializeFile<T>(string fileName)
    {
        T? info = default;

        try
        {
            string text = ConfigurationFileIO.ReadAllText(fileName);
            info = DeserializeObject<T>(text);
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] DeserializeFile failed, detail: {e}.");
        }
        return info;
    }
}
