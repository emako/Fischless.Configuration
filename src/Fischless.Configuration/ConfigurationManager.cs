using System;
using System.IO;

namespace Fischless.Configuration;

/// <summary>
/// Static manager that holds the application's configuration state and provides
/// helper methods to load and save the configuration to a persistent file.
/// </summary>
public class ConfigurationManager
{
    /// <summary>
    /// Event invoked after the configuration cache is reinitialized.
    /// </summary>
    public static event Action? Reloaded = null!;

    /// <summary>
    /// Path to the configuration file used for loading and saving.
    /// This must be set via <see cref="Setup(string)"/> before using load/save operations.
    /// </summary>
    public static string FilePath { get; private set; } = null!;

    /// <summary>
    /// The in-memory cache that stores configuration values.
    /// </summary>
    public static ConfigurationCache Cache { get; private set; } = Init();

    /// <summary>
    /// Serializer used for reading and writing configuration files.
    /// Must be assigned by the application (for example, to JSON, YAML or INI serializer).
    /// </summary>
    public static IConfigurationSerializer ConfigurationSerializer { get; set; } = null!;

    /// <summary>
    /// Initialize manager state and set the configuration file path.
    /// This will (re)initialize the cache and persist the current cache to disk.
    /// </summary>
    /// <param name="filePath">Full path of the configuration file.</param>
    public static void Setup(string filePath)
    {
        FilePath = filePath;
        Cache = Init();
        Save();
    }

    /// <summary>
    /// Initialize and return a <see cref="ConfigurationCache"/> instance.
    /// If the configured file exists it will attempt to load the cache from disk,
    /// otherwise a new empty cache is returned.
    /// </summary>
    /// <returns>An initialized <see cref="ConfigurationCache"/>.</returns>
    public static ConfigurationCache Init()
    {
        ConfigurationCache instance = null!;

        if (File.Exists(FilePath))
        {
            instance = Load();
        }

        instance ??= new();
        return instance;
    }

    /// <summary>
    /// Reinitialize the cache from the file and invoke the <see cref="Reloaded"/> event.
    /// </summary>
    public static void Reinit()
    {
        Cache = Init();
        Reloaded?.Invoke();
    }

    /// <summary>
    /// Load the cache from the configured <see cref="FilePath"/>.
    /// </summary>
    /// <returns>The loaded <see cref="ConfigurationCache"/>, or an empty cache on failure.</returns>
    public static ConfigurationCache Load()
    {
        return LoadFrom(FilePath);
    }

    /// <summary>
    /// Load a <see cref="ConfigurationCache"/> from the specified filename.
    /// Any exceptions are swallowed and an empty cache is returned on error.
    /// </summary>
    /// <param name="filename">File to load the configuration from.</param>
    /// <returns>The loaded cache or a new empty cache on error.</returns>
    public static ConfigurationCache LoadFrom(string filename)
    {
        try
        {
            return ConfigurationSerializer.DeserializeFile<ConfigurationCache>(filename) ?? new();
        }
        catch (Exception e)
        {
            _ = e;
            return new();
        }
    }

    /// <summary>
    /// Save the current cache to the configured <see cref="FilePath"/>.
    /// </summary>
    /// <returns>True on success, false otherwise.</returns>
    public static bool Save()
    {
        return SaveAs(FilePath);
    }

    /// <summary>
    /// Save the current cache to the specified filename. If overwrite is false and
    /// the file already exists, this method returns true without writing.
    /// </summary>
    /// <param name="filename">Target filename to write the cache to.</param>
    /// <param name="overwrite">Whether to overwrite an existing file.</param>
    /// <returns>True on success or when not overwriting an existing file; false on error.</returns>
    public static bool SaveAs(string filename, bool overwrite = true)
    {
        if (!overwrite && File.Exists(filename))
        {
            return true;
        }
        return ConfigurationSerializer.SerializeFile(FilePath, Cache);
    }

    /// <summary>
    /// Save an arbitrary object to the specified file using the configured serializer.
    /// If overwrite is false and the file already exists, this method returns true
    /// without writing.
    /// </summary>
    /// <param name="filename">Target filename to write to.</param>
    /// <param name="obj">Object to serialize and write.</param>
    /// <param name="overwrite">Whether to overwrite an existing file.</param>
    /// <returns>True on success or when not overwriting an existing file; false on error.</returns>
    public static bool SaveAs(string filename, object obj, bool overwrite = true)
    {
        if (!overwrite && File.Exists(filename))
        {
            return true;
        }
        return ConfigurationSerializer.SerializeFile(filename, obj);
    }
}
