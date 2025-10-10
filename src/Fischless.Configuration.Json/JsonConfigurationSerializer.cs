using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.IO;

namespace Fischless.Configuration;

/// <summary>
/// JSON serializer implementation using Newtonsoft.Json.
/// </summary>
public class JsonConfigurationSerializer : IConfigurationSerializer
{
    /// <summary>
    /// Formatting to use when serializing JSON. Defaults to <see cref="Formatting.Indented"/>.
    /// </summary>
    public Formatting Formatting { get; set; } = Formatting.Indented;

    /// <inheritdoc />
    public string SerializeObject<T>(T? obj)
    {
        return JsonConvert.SerializeObject(obj, Formatting);
    }

    /// <inheritdoc />
    public T? DeserializeObject<T>(string input)
    {
        return JsonConvert.DeserializeObject<T>(input);
    }

    /// <inheritdoc />
    public bool SerializeFile<T>(string fileName, T? obj)
    {
        bool ret = false;

        try
        {
            string jsonString = SerializeObject(obj);
            File.WriteAllText(fileName, jsonString);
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
            string jsonString = File.ReadAllText(fileName);
            info = DeserializeObject<T>(jsonString);
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] DeserializeFile failed, detail: {e}.");
        }
        return info;
    }
}
