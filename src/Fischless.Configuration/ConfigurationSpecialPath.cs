using System;
using System.IO;

namespace Fischless.Configuration;

/// <summary>
/// Helper methods for creating application-specific configuration file paths.
/// The implementation uses the current user's Documents folder as the base
/// location and provides helpers to combine folder and file names and ensure
/// directories exist.
/// </summary>
public static class ConfigurationSpecialPath
{
    /// <summary>
    /// Return the folder path for the optional subfolder under the configured base folder.
    /// </summary>
    /// <param name="optionFolder">Optional subfolder name (application name recommended).</param>
    /// <param name="specialFolder">Optional per-call override for which Environment.SpecialFolder to resolve.
    /// <returns>The combined folder path.</returns>
    public static string GetFolder(string? optionFolder = null, Environment.SpecialFolder specialFolder = Environment.SpecialFolder.MyDocuments)
    {
        string basePath = Environment.GetFolderPath(specialFolder);

        if (optionFolder is null) return basePath;
        return Path.Combine(basePath, optionFolder);
    }

    /// <summary>
    /// Build a full file path by combining the configured base folder (and optional app folder)
    /// with the provided base file name. Ensures the containing directory exists.
    /// </summary>
    /// <param name="baseName">File name (or relative path) to combine. If null an empty string is used.</param>
    /// <param name="appName">Optional application folder name under the base folder.</param>
    /// <param name="specialFolder">Optional per-call override for which Environment.SpecialFolder to resolve.
    /// <returns>The resulting full file path. The directory is created if missing.</returns>
    public static string GetPath(string? baseName = null, string? appName = null, Environment.SpecialFolder specialFolder = Environment.SpecialFolder.MyDocuments)
    {
        // Forward the per-call specialFolder to GetFolder so callers can override resolution per-call.
        string configPath = Path.Combine(GetFolder(appName, specialFolder), baseName ?? string.Empty);

        // Determine the directory that should contain the resulting path.
        // Path.GetDirectoryName may return null for root paths (e.g. "C:\\"),
        // in which case there's nothing to create.
        string? directory = Path.GetDirectoryName(configPath);

        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return configPath;
    }
}
