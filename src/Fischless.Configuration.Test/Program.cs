namespace Fischless.Configuration.Test;

/// <summary>
/// Small test program that demonstrates configuring the serializer,
/// reading and writing a sample configuration value and saving the
/// configuration file to disk.
/// </summary>
internal class Program
{
    public static void Main(string[] args)
    {
        if (args is ["--self-test"])
        {
            Environment.ExitCode = PersistenceTests.Run();
            return;
        }

        string configExt = null!;

#if YAML || true
        ConfigurationManager.ConfigurationSerializer = new YamlConfigurationSerializer();
        configExt = ".yaml";
#elif JSON || false
        ConfigurationManager.ConfigurationSerializer = new JsonConfigurationSerializer();
        configExt = ".json";
#elif INI || false
        ConfigurationManager.ConfigurationSerializer = new IniConfigurationSerializer();
        configExt = ".ini";
#endif
        ConfigurationManager.Setup(ConfigurationSpecialPath.GetPath($"config{configExt}", "Fischless.Configuration.Test", Environment.SpecialFolder.MyDocuments));

        string lang1 = Configurations.Language.Get();
        Configurations.Language.Set("en");
        string lang2 = Configurations.Language.Get();

        ConfigurationManager.Save();
    }
}
