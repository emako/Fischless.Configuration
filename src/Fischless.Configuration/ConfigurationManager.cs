using System;
using System.Diagnostics;
using System.IO;

namespace Fischless.Configuration;

/// <summary>
/// Static manager that holds the application's configuration state and provides
/// helper methods to load and save the configuration to a persistent file.
/// </summary>
public class ConfigurationManager
{
    private static readonly object Sync = new();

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
    public static ConfigurationCache Cache { get; private set; } = new();

    /// <summary>
    /// Serializer used for reading and writing configuration files.
    /// Must be assigned by the application (for example, to JSON, YAML or INI serializer).
    /// </summary>
    public static IConfigurationSerializer ConfigurationSerializer { get; set; } = null!;

    /// <summary>
    /// Whether overwriting <see cref="FilePath"/> first keeps its previous contents as <see cref="FilePath"/> + ".bak",
    /// with any serializer. Other files are never backed up, and neither is a blank configuration file.
    /// Off by default. Disabling backups leaves existing .bak files untouched.
    /// </summary>
    public static bool EnableBackup { get; set; } = false;

    /// <summary>
    /// Whether the last <see cref="Setup(string)"/> or <see cref="Reinit"/> could not load an existing configuration file.
    /// While true, writes to <see cref="FilePath"/> are refused so the file can be repaired.
    /// A missing file, or one containing only whitespace or NUL characters, loads as an empty configuration instead.
    /// </summary>
    public static bool LoadFailed { get; private set; }

    /// <summary>
    /// Initialize manager state and set the configuration file path.
    /// Creates a missing file without replacing a concurrent writer's configuration.
    /// If the existing file cannot be loaded, <see cref="LoadFailed"/> is set.
    /// </summary>
    /// <param name="filePath">Full path of the configuration file.</param>
    /// <exception cref="InvalidOperationException"><see cref="ConfigurationSerializer"/> is not set.</exception>
    public static void Setup(string filePath)
    {
        if (ConfigurationSerializer is null)
        {
            throw new InvalidOperationException($"Set {nameof(ConfigurationSerializer)} before calling {nameof(Setup)}.");
        }

        lock (Sync)
        {
            FilePath = filePath;
            ConfigurationCache empty = new();
            if (!File.Exists(filePath) && ConfigurationFileIO.TryCreateFile(filePath,
                temp => ConfigurationSerializer.SerializeFile(temp, empty)))
            {
                Cache = empty;
                LoadFailed = false;
                return;
            }

            // Another process may have created the file while we were serializing.
            ReloadCache(empty);
        }
    }

    /// <summary>
    /// Initialize and return a <see cref="ConfigurationCache"/> instance.
    /// If the configured file exists it will attempt to load the cache from disk,
    /// otherwise a new empty cache is returned.
    /// </summary>
    /// <returns>An initialized <see cref="ConfigurationCache"/>.</returns>
    public static ConfigurationCache Init()
    {
        return File.Exists(FilePath) ? Load() : new();
    }

    /// <summary>
    /// Reinitialize the cache from the file and invoke the <see cref="Reloaded"/> event.
    /// If the file is missing or cannot be loaded, the current cache is retained;
    /// check <see cref="LoadFailed"/> to tell the two apart.
    /// </summary>
    public static void Reinit()
    {
        lock (Sync)
        {
            ReloadCache(Cache);
        }
        Reloaded?.Invoke();
    }

    private static void ReloadCache(ConfigurationCache fallback)
    {
        ConfigurationCache? loaded = TryLoadFrom(FilePath);
        LoadFailed = loaded is null && HasContent(FilePath);
        Cache = loaded ?? fallback;
    }

    private static bool HasContent(string filename)
    {
        try
        {
            if (!File.Exists(filename)) return false;
            foreach (char c in ConfigurationFileIO.ReadAllText(filename))
            {
                if (c != '\0' && !char.IsWhiteSpace(c)) return true;
            }
            return false;
        }
        catch (Exception e)
        {
            // An unreadable file stays protected.
            Debug.WriteLine($"[Fischless.Configuration] Content check failed: {e}");
            return true;
        }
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
        return TryLoadFrom(filename) ?? new();
    }

    private static ConfigurationCache? TryLoadFrom(string filename)
    {
        try
        {
            return ConfigurationSerializer.DeserializeFile<ConfigurationCache>(filename);
        }
        catch (Exception e)
        {
            Debug.WriteLine($"[Fischless.Configuration] Load failed: {e}");
            return null;
        }
    }

    /// <summary>
    /// Save the current cache to the configured <see cref="FilePath"/>.
    /// Returns false without writing while <see cref="LoadFailed"/> is true.
    /// </summary>
    /// <returns>True on success, false otherwise.</returns>
    public static bool Save()
    {
        return SaveAs(FilePath);
    }

    /// <summary>
    /// Save the current cache to the specified filename. If overwrite is false and
    /// the file already exists, this method returns true without writing.
    /// Overwriting <see cref="FilePath"/> follows the rules of <see cref="Save"/> and <see cref="EnableBackup"/>.
    /// </summary>
    /// <param name="filename">Target filename to write the cache to.</param>
    /// <param name="overwrite">Whether to overwrite an existing file.</param>
    /// <returns>True on success or when not overwriting an existing file; false on error.</returns>
    public static bool SaveAs(string filename, bool overwrite = true)
    {
        return SaveTo(filename, overwrite, path => ConfigurationSerializer.SerializeFile(path, Cache));
    }

    /// <summary>
    /// Save an arbitrary object to the specified file using the configured serializer.
    /// If overwrite is false and the file already exists, this method returns true
    /// without writing.
    /// Overwriting <see cref="FilePath"/> follows the rules of <see cref="Save"/> and <see cref="EnableBackup"/>.
    /// </summary>
    /// <param name="filename">Target filename to write to.</param>
    /// <param name="obj">Object to serialize and write.</param>
    /// <param name="overwrite">Whether to overwrite an existing file.</param>
    /// <returns>True on success or when not overwriting an existing file; false on error.</returns>
    public static bool SaveAs(string filename, object obj, bool overwrite = true)
    {
        return SaveTo(filename, overwrite, path => ConfigurationSerializer.SerializeFile(path, obj));
    }

    private static bool SaveTo(string filename, bool overwrite, Func<string, bool> write)
    {
        lock (Sync)
        {
            if (!overwrite)
            {
                if (File.Exists(filename)) return true;
                // A concurrent creator also satisfies the no-overwrite contract.
                return ConfigurationFileIO.TryCreateFile(filename, write) || File.Exists(filename);
            }

            if (IsConfigurationFile(filename))
            {
                if (LoadFailed) return false;
                if (EnableBackup && HasContent(filename) && !ConfigurationFileIO.TryCopyFile(filename, FilePath + ".bak"))
                {
                    return false;
                }
            }

            return write(filename);
        }
    }

    private static bool IsConfigurationFile(string filename)
    {
        try
        {
            // Ignore case on every platform: a false match only refuses a write, a missed match could overwrite the protected file.
            return string.Equals(Path.GetFullPath(filename), Path.GetFullPath(FilePath), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            // Invalid paths are rejected by the serializer.
            return false;
        }
    }
}
