using IniParser;
using IniParser.Model;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

#pragma warning disable IDE0130 // Namespace does not match folder structure

// The `Fischless.Configuration` extension library keep consistent namespace
namespace Fischless.Configuration;

#pragma warning restore IDE0130 // Namespace does not match folder structure

[Obsolete(nameof(NotImplementedException))]
/// <summary>
/// Basic INI serializer using the IniParser library. The implementation
/// serializes public properties of the provided type into a single section
/// (configurable via <see cref="SectionName"/>). Note: this serializer is
/// simplistic and intended for small POCO configuration objects.
/// </summary>
public class IniConfigurationSerializer : IConfigurationSerializer
{
    /// <summary>
    /// Lazy-initialized parser/writer from the IniParser package.
    /// </summary>
    public Lazy<FileIniDataParser> IniParser { get; protected private set; } = new(() => new());

    /// <summary>
    /// Section name used when writing and reading INI keys.
    /// </summary>
    public string SectionName { get; set; } = "Settings";

    /// <inheritdoc />
    public string SerializeObject<T>(T? obj)
    {
        IniData iniData = new();
        Type type = typeof(T);

        foreach (PropertyInfo property in type.GetProperties())
        {
            string? value = property.GetValue(obj)?.ToString();
            if (value != null)
            {
                iniData[SectionName][property.Name] = value;
            }
        }

        // IniParser expects a StreamWriter; write to a MemoryStream and return the UTF-8 text.
        using var ms = new MemoryStream();
        using (var streamWriter = new StreamWriter(ms, Encoding.UTF8, 1024, leaveOpen: true))
        {
            IniParser.Value.WriteData(streamWriter, iniData);
            streamWriter.Flush();
        }

        ms.Position = 0;
        using var reader = new StreamReader(ms, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <inheritdoc />
    public T? DeserializeObject<T>(string input)
    {
        IniData iniData = IniParser.Value.Parser.Parse(input);
        T? obj = Activator.CreateInstance<T>();

        foreach (PropertyInfo property in typeof(T).GetProperties())
        {
            string value = iniData[SectionName][property.Name];
            if (!string.IsNullOrEmpty(value))
            {
                property.SetValue(obj, Convert.ChangeType(value, property.PropertyType));
            }
        }

        return obj;
    }

    /// <inheritdoc />
    public bool SerializeFile<T>(string fileName, T? obj)
    {
        bool ret = false;

        try
        {
            string iniString = SerializeObject(obj);
            File.WriteAllText(fileName, iniString);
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
            var iniString = File.ReadAllText(fileName);
            info = DeserializeObject<T>(iniString);
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] DeserializeFile failed, detail: {e}.");
        }
        return info;
    }
}
