using System;
using System.Diagnostics;
using System.IO;

namespace Fischless.Configuration;

/// <summary>
/// Process-wide serialized, atomic file helpers for configuration serializers.
/// Avoids <see cref="File.CreateText"/> truncation races that can wipe config files.
/// </summary>
public static class ConfigurationFileIO
{
    private static readonly object Gate = new();

    /// <summary>
    /// Reads all text from <paramref name="fileName"/> under the process-wide file gate.
    /// </summary>
    public static string ReadAllText(string fileName)
    {
        lock (Gate)
        {
            return File.ReadAllText(fileName);
        }
    }

    /// <summary>
    /// Writes <paramref name="contents"/> atomically under the process-wide file gate:
    /// a temporary file is flushed to disk, then replaces or is moved to <paramref name="fileName"/>.
    /// </summary>
    /// <returns>True on success; false if an I/O error occurred.</returns>
    public static bool WriteAllTextAtomic(string fileName, string contents)
    {
        return WriteAtomic(fileName, temp =>
        {
            using FileStream stream = CreateTempStream(temp, fileName);
            using StreamWriter writer = new(stream);
            writer.Write(contents);
            writer.Flush();
            stream.Flush(flushToDisk: true);
            return true;
        }, overwrite: true);
    }

    // Stage through SerializeFile so custom serializers retain their file representation.
    internal static bool TryCreateFile(string fileName, Func<string, bool> write)
    {
        return WriteAtomic(fileName, write, overwrite: false);
    }

    internal static bool TryCopyFile(string sourceFileName, string destFileName)
    {
        return WriteAtomic(destFileName, temp =>
        {
            byte[] contents = File.ReadAllBytes(sourceFileName);
            using FileStream stream = CreateTempStream(temp, sourceFileName);
            stream.Write(contents, 0, contents.Length);
            stream.Flush(flushToDisk: true);
            return true;
        }, overwrite: true);
    }

    internal static void ReplaceOrRestore(string tempPath, string fileName)
    {
        try
        {
            File.Replace(tempPath, fileName, null, ignoreMetadataErrors: true);
        }
        catch (Exception) when (File.Exists(tempPath) && !File.Exists(fileName))
        {
            // ReplaceFile errors 1176 and 1177 can leave nothing at the destination; the temporary file then holds the only copy.
            File.Move(tempPath, fileName);
        }
    }

    private static FileStream CreateTempStream(string temp, string modeSource)
    {
#if NET7_0_OR_GREATER
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows() && File.Exists(modeSource))
        {
            // On Unix the replacement keeps the temporary file's mode, not the destination's.
            options.UnixCreateMode = File.GetUnixFileMode(modeSource);
        }
        return new FileStream(temp, options);
#else
        // Older targets have no UnixFileMode API. Copying first inherits the original mode.
        if (Path.DirectorySeparatorChar == '/' && File.Exists(modeSource))
        {
            File.Copy(modeSource, temp);
            return new FileStream(temp, FileMode.Truncate, FileAccess.Write, FileShare.None);
        }
        return new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
#endif
    }

    private static bool WriteAtomic(string fileName, Func<string, bool> write, bool overwrite)
    {
        lock (Gate)
        {
            string? tempPath = null;
            bool replacing = false;
            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(fileName))!;
                Directory.CreateDirectory(directory);
                tempPath = Path.Combine(directory, $"~fischless-{Path.GetRandomFileName().Replace(".", "")}.tmp");
                if (!write(tempPath))
                {
                    return false;
                }

                if (overwrite && File.Exists(fileName))
                {
                    replacing = true;
                    ReplaceOrRestore(tempPath, fileName);
                }
                else
                {
                    // Fails if the file appeared meanwhile. On Unix .NET checks before rename(), leaving a narrow race.
                    File.Move(tempPath, fileName);
                }

                tempPath = null;
                return true;
            }
            catch (Exception e)
            {
                Debug.WriteLine($"[Fischless.Configuration] Atomic write failed: {e}");
                return false;
            }
            finally
            {
                // After a failed replace with nothing at the destination, the temporary file is the only copy.
                if (tempPath != null && (!replacing || File.Exists(fileName)))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (Exception e)
                    {
                        Debug.WriteLine($"[Fischless.Configuration] Temporary file cleanup failed: {e}");
                    }
                }
            }
        }
    }
}
