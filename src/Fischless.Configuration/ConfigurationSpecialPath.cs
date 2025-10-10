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
    // Intentionally using MyDocuments to keep behavior consistent with the original code.
    private static readonly string _localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    /// <summary>
    /// Return the folder path for the optional subfolder under the user's Documents folder.
    /// </summary>
    /// <param name="optionFolder">Optional subfolder name (application name recommended).</param>
    /// <returns>The combined folder path.</returns>
    public static string GetFolder(string? optionFolder = null)
    {
        if (optionFolder is null) return _localApplicationData;
        return Path.Combine(_localApplicationData, optionFolder);
    }

    /// <summary>
    /// Build a full file path by combining the configured Documents folder (and optional app folder)
    /// with the provided base file name. Ensures the containing directory exists.
    /// </summary>
    /// <param name="baseName">File name (or relative path) to combine. If null an empty string is used.</param>
    /// <param name="appName">Optional application folder name under the Documents folder.</param>
    /// <returns>The resulting full file path. The directory is created if missing.</returns>
    public static string GetPath(string? baseName = null, string? appName = null)
    {
        string configPath = Path.Combine(GetFolder(appName), baseName ?? string.Empty);

        if (!Directory.Exists(new FileInfo(configPath).DirectoryName))
        {
            Directory.CreateDirectory(new FileInfo(configPath).DirectoryName!);
        }
        return configPath;
    }
}
