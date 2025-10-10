using System;
using System.Diagnostics;
using System.IO;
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
        bool ret = false;

        try
        {
            string str = Serializer.Value.Serialize(obj);
            using StreamWriter streamWriter = File.CreateText(fileName);

            streamWriter.Write(str);
            streamWriter.Flush();
            ret = true;
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] SerializeFile failed, detail: {e}.");
        }
        return ret;
    }

    /// <inheritdoc />
    public T? DeserializeFile<T>(string fileName)
    {
        T? info = default;

        try
        {
            using StreamReader reader = new(fileName);
            info = Deserializer.Value.Deserialize<T>(reader);
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] DeserializeFile failed, detail: {e}.");
        }
        return info;
    }
}
