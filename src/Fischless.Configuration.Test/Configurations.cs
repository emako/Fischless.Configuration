using System.Reflection;

namespace Fischless.Configuration.Test;

[Obfuscation]
/// <summary>
/// Example configuration definitions used by the test project.
/// </summary>
public static class Configurations
{
    /// <summary>
    /// Example language configuration setting.
    /// </summary>
    public static ConfigurationDefinition<string> Language { get; } = new(nameof(Language), string.Empty);
}
