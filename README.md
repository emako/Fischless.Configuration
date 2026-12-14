[![NuGet](https://img.shields.io/nuget/v/Fischless.Configuration.svg)](https://nuget.org/packages/Fischless.Configuration) [![GitHub license](https://img.shields.io/github/license/emako/Fischless.Configuration)](https://github.com/emako/Fischless.Configuration/blob/master/LICENSE) [![Actions](https://github.com/emako/Fischless.Configuration/actions/workflows/library.nuget.yml/badge.svg)](https://github.com/emako/Fischless.Configuration/actions/workflows/library.nuget.yml)

# Fischless.Configuration

A simple configuration library used for [Fischless](https://github.com/GenshinMatrix/Fischless).

The library may not offer the highest performance, but it is highly convenient to use.

Install `ConfigurationSerializer` from nuget:

| Name                         | Nuget                                                        |
| ---------------------------- | ------------------------------------------------------------ |
| Fischless.Configuration.Json | [![NuGet](https://img.shields.io/nuget/v/Fischless.Configuration.Json.svg)](https://nuget.org/packages/Fischless.Configuration.Json) |
| Fischless.Configuration.Yaml | [![NuGet](https://img.shields.io/nuget/v/Fischless.Configuration.Yaml.svg)](https://nuget.org/packages/Fischless.Configuration.Yaml) |
| Fischless.Configuration.Ini  | Not available                                                |

Another configuration library [here](https://github.com/lemutec/LyricStudio/tree/master/src/Desktop/LyricStudio/Core/Configuration) used for LyricStudio.

## Usage

1. Definition of yours in `Configurations.cs`.

```c#
public static class Configurations
{
    public static ConfigurationDefinition<string> Language { get; } = new(nameof(Language), string.Empty);
}
```

2. Use `ConfigurationManager` to read and write configurations file.

```c#
// Configurations setup of ConfigurationSerializer and FileName.
ConfigurationManager.ConfigurationSerializer = new JsonConfigurationSerializer(); // YamlConfigurationSerializer
ConfigurationManager.Setup(ConfigurationSpecialPath.GetPath($"config.yaml", "yourAppName", Environment.SpecialFolder.MyDocuments));

// Configurations Getter and Setter
string lang1 = Configurations.Language.Get();
Configurations.Language.Set("en");
string lang2 = Configurations.Language.Get();

// Save Configurations into your file.
ConfigurationManager.Save();
```

`Setup` creates a missing file without overwriting an existing one. The built-in
serializers write to a temporary file, flush it to disk and then replace the target,
so an interrupted save leaves either the old or the new file. Because the file is
replaced rather than rewritten in place, hard links to it are not preserved, and on
Unix a symbolic link at the configuration path is replaced by a regular file.

Backups are **off by default**. Set `ConfigurationManager.EnableBackup = true;` to
keep the previous version as `<filename>.bak` whenever the configuration file is
overwritten, with any serializer. Exports to other paths never create backups, and a
blank configuration file never replaces an existing backup. Disabling backups leaves
existing `.bak` files untouched.

If `Setup` or `Reinit` cannot load an existing configuration file,
`ConfigurationManager.LoadFailed` becomes `true` and `Save()` returns `false` without
touching the file. Use `SaveAs(otherPath)` to export pending changes, then repair or
delete the original file (or restore an available backup) and call `Reinit()`.
A missing file, or one that contains only whitespace or NUL characters, loads as an
empty configuration.

Run the persistence tests in isolated temporary directories with
`dotnet run --project src/Fischless.Configuration.Test -- --self-test`.

