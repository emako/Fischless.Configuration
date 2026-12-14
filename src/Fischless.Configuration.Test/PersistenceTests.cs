namespace Fischless.Configuration.Test;

internal static class PersistenceTests
{
    public static int Run()
    {
        int failures = 0;

        void Test(string name, Action<string> test)
        {
            DirectoryInfo folder = Directory.CreateTempSubdirectory("Fischless-");
            bool previousBackupSetting = ConfigurationManager.EnableBackup;
            try
            {
                ConfigurationManager.ConfigurationSerializer = new JsonConfigurationSerializer();
                test(Path.Combine(folder.FullName, "config"));
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception e)
            {
                failures++;
                Console.Error.WriteLine($"FAIL {name}: {e.Message}");
            }
            finally
            {
                ConfigurationManager.EnableBackup = previousBackupSetting;
                folder.Delete(recursive: true);
            }
        }

        Test("backups disabled by default", DefaultBackupPolicy);
        Test("JSON round trip", path => RoundTrip(path, new JsonConfigurationSerializer()));
        Test("YAML round trip", path => RoundTrip(path, new YamlConfigurationSerializer()));
#pragma warning disable CS0618 // The INI serializer supports simple property-based objects only.
        Test("INI round trip", path => RoundTrip(path, new IniConfigurationSerializer()));
#pragma warning restore CS0618
        Test("first save and backup rotation", FirstSave);
        Test("invalid JSON and valid backup", path => FailedLoad(path, new JsonConfigurationSerializer()));
        Test("invalid YAML and valid backup", path => FailedLoad(path, new YamlConfigurationSerializer()));
        Test("failed reload", FailedReload);
        Test("reload after the file was deleted", DeletedFileReload);
        Test("blank files load as empty", BlankFile);
        Test("missing serializer", MissingSerializer);
        Test("SaveAs destination and overwrite flag", SaveAs);
        Test("competing first writer", ConcurrentCreate);
        Test("long filename", LongFilename);
        Test("failed write cleanup", FailedWrite);
        Test("interrupted replace keeps new data", InterruptedReplace);
        Test("concurrent reads and writes", ConcurrentIO);
        if (OperatingSystem.IsWindows())
        {
            Test("locked configuration", LockedFile);
        }
        else
        {
            Test("Unix file permissions", UnixPermissions);
        }
        return failures == 0 ? 0 : 1;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public sealed class Settings
    {
        public string Language { get; set; } = "";
    }

    private static void DefaultBackupPolicy(string path)
    {
        ConfigurationManager.ConfigurationSerializer = new YamlConfigurationSerializer();
        ConfigurationManager.Setup(path);
        Configurations.Language.Set("en");
        Check(ConfigurationManager.Save(), "save failed");
        Configurations.Language.Set("zh");
        Check(ConfigurationManager.Save(), "replacement failed");
        ConfigurationManager.Reinit();
        Check(Configurations.Language.Get() == "zh", "replacement not readable");
        Check(!File.Exists(path + ".bak"), "default save created a backup");
    }

    private static void RoundTrip(string path, IConfigurationSerializer serializer)
    {
        ConfigurationManager.EnableBackup = true;
        Check(serializer.SerializeFile(path, new Settings { Language = "中文" }), "create failed");
        Check(serializer.DeserializeFile<Settings>(path)?.Language == "中文", "read failed");
        Check(serializer.SerializeFile(path, new Settings { Language = "en" }), "replace failed");
        Check(serializer.DeserializeFile<Settings>(path)?.Language == "en", "replacement not readable");
        Check(!File.Exists(path + ".bak"), "serializer created a backup");
    }

    private static void FirstSave(string path)
    {
        ConfigurationManager.EnableBackup = true;
        path = Path.Combine(path, "nested", "config.json");
        ConfigurationManager.Setup(path);
        Check(File.Exists(path) && !File.Exists(path + ".bak"), "initial creation failed");
        Configurations.Language.Set("en");
        Check(ConfigurationManager.Save(), "first save failed");
        string original = File.ReadAllText(path);
        Configurations.Language.Set("zh");
        Check(ConfigurationManager.Save(), "second save failed");
        Check(File.ReadAllText(path + ".bak") == original, "backup did not rotate");
        ConfigurationManager.Setup(path);
        Check(Configurations.Language.Get() == "zh", "saved value missing");
        Check(File.ReadAllText(path + ".bak") == original, "setup rewrote the file");
        ConfigurationManager.EnableBackup = false;
        Configurations.Language.Set("ja");
        Check(ConfigurationManager.Save(), "save after disabling backups failed");
        Check(File.ReadAllText(path + ".bak") == original, "disabled backup was modified or removed");
    }

    private static void FailedLoad(string path, IConfigurationSerializer serializer)
    {
        ConfigurationManager.EnableBackup = true;
        ConfigurationManager.ConfigurationSerializer = serializer;
        const string broken = "{\"broken\": [";
        const string valid = "{\"Language\":\"zh\"}";
        File.WriteAllText(path, broken);
        File.WriteAllText(path + ".bak", valid);
        ConfigurationManager.Setup(path);
        Check(ConfigurationManager.LoadFailed, "load failure not reported");
        Configurations.Language.Set("en");
        bool saved = ConfigurationManager.Save();
        Check(File.ReadAllText(path + ".bak") == valid, "last valid backup lost");
        Check(!saved && File.ReadAllText(path) == broken, "failed load allowed overwrite");
        Check(!ConfigurationManager.SaveAs(path), "SaveAs bypassed failed load protection");
        string alias = Path.Combine(Path.GetDirectoryName(path)!, ".", Path.GetFileName(path).ToUpperInvariant());
        Check(!ConfigurationManager.SaveAs(alias, new Settings()), "object overload bypassed failed load protection");
        Check(!ConfigurationManager.SaveAs(""), "invalid path accepted");
        Check(ConfigurationManager.SaveAs(path + ".export"), "cannot export changes");
        File.Copy(path + ".bak", path, overwrite: true);
        ConfigurationManager.Reinit();
        Check(!ConfigurationManager.LoadFailed && Configurations.Language.Get() == "zh" && ConfigurationManager.Save(),
            "repaired file still blocked");
    }

    private static void FailedReload(string path)
    {
        ConfigurationManager.Setup(path);
        Configurations.Language.Set("zh");
        File.WriteAllText(path, "{broken");
        ConfigurationManager.Reinit();
        Check(ConfigurationManager.LoadFailed, "load failure not reported");
        Check(Configurations.Language.Get() == "zh", "reload lost the in-memory value");
        Check(!ConfigurationManager.Save() && File.ReadAllText(path) == "{broken", "corrupt file overwritten");
    }

    private static void DeletedFileReload(string path)
    {
        ConfigurationManager.Setup(path);
        Configurations.Language.Set("en");
        File.Delete(path);
        ConfigurationManager.Reinit();
        Check(!ConfigurationManager.LoadFailed, "missing file reported as a load failure");
        Check(Configurations.Language.Get() == "en", "reload lost the in-memory value");
        Check(ConfigurationManager.Save(), "save blocked after the file was deleted");
        Check((string?)ConfigurationManager.LoadFrom(path)["Language"] == "en", "file not recreated");
    }

    private static void BlankFile(string path)
    {
        ConfigurationManager.EnableBackup = true;
        const string backup = "{\"Language\":\"zh\"}";
        File.WriteAllText(path + ".bak", backup);
        foreach (byte[] blank in new[] { Array.Empty<byte>(), "  \r\n"u8.ToArray(), new byte[64] })
        {
            File.WriteAllBytes(path, blank);
            ConfigurationManager.Setup(path);
            Check(!ConfigurationManager.LoadFailed, "blank file reported as a load failure");
            Configurations.Language.Set("en");
            Check(ConfigurationManager.Save(), "blank file not replaced");
            Check((string?)ConfigurationManager.LoadFrom(path)["Language"] == "en", "saved value missing");
            Check(File.ReadAllText(path + ".bak") == backup, "blank file replaced the backup");
        }
    }

    private static void MissingSerializer(string path)
    {
        ConfigurationManager.ConfigurationSerializer = null!;
        bool threw = false;
        try
        {
            ConfigurationManager.Setup(path);
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Check(threw && !File.Exists(path), "Setup accepted a missing serializer");
    }

    private static void SaveAs(string path)
    {
        ConfigurationManager.Setup(path);
        string original = File.ReadAllText(path);
        Configurations.Language.Set("zh");
        string copy = path + ".copy";
        Check(ConfigurationManager.SaveAs(copy) && File.Exists(copy), "wrong output path");
        Check(File.ReadAllText(path) == original, "SaveAs changed the original");
        Configurations.Language.Set("en");
        Check(ConfigurationManager.SaveAs(copy, overwrite: false), "skip existing file failed");
        Check((string?)ConfigurationManager.LoadFrom(copy)["Language"] == "zh", "existing file overwritten");
        ConfigurationManager.EnableBackup = true;
        Check(ConfigurationManager.SaveAs(copy) && !File.Exists(copy + ".bak"), "export created a backup");
    }

    private static void ConcurrentCreate(string path)
    {
        // Publish the other writer's file after Setup checks for existence but before it commits.
        ConfigurationManager.ConfigurationSerializer = new CompetingWriter(path);
        ConfigurationManager.Setup(path);
        Check(File.ReadAllText(path) == CompetingWriter.Winner, "setup replaced another writer's file");
        Check(Configurations.Language.Get() == "zh", "setup did not load the winning file");
        string copy = path + ".copy";
        ConfigurationManager.ConfigurationSerializer = new CompetingWriter(copy);
        Check(ConfigurationManager.SaveAs(copy, new Settings(), overwrite: false), "concurrent creation failed");
        Check(File.ReadAllText(copy) == CompetingWriter.Winner, "SaveAs overwrote another writer's file");
        Check(Directory.GetFiles(Path.GetDirectoryName(path)!).Length == 2, "temporary file leaked");
    }

    private sealed class CompetingWriter(string path) : IConfigurationSerializer
    {
        public const string Winner = "{\"Language\":\"zh\"}";
        private readonly JsonConfigurationSerializer json = new();

        public bool SerializeFile<T>(string fileName, T? obj)
        {
            File.WriteAllText(path, Winner);
            return json.SerializeFile(fileName, obj);
        }

        public string SerializeObject<T>(T? obj) => json.SerializeObject(obj);
        public T? DeserializeObject<T>(string input) => json.DeserializeObject<T>(input);
        public T? DeserializeFile<T>(string fileName) => json.DeserializeFile<T>(fileName);
    }

    private static void LongFilename(string path)
    {
        ConfigurationManager.EnableBackup = true;
        path += new string('x', 220);
        ConfigurationManager.Setup(path);
        Configurations.Language.Set("en");
        Check(ConfigurationManager.Save(), "valid filename rejected");
        Configurations.Language.Set("zh");
        Check(ConfigurationManager.Save(), "replacement failed");
        Check((string?)ConfigurationManager.LoadFrom(path)["Language"] == "zh", "wrong contents");
        Check((string?)ConfigurationManager.LoadFrom(path + ".bak")["Language"] == "en", "wrong backup");
    }

    private static void FailedWrite(string path)
    {
        Directory.CreateDirectory(path);
        Check(!ConfigurationFileIO.WriteAllTextAtomic(path, "data"), "writing to directory succeeded");
        Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!).Any(), "temporary file leaked");
    }

    private static void InterruptedReplace(string path)
    {
        // Same state as ReplaceFile errors 1176 and 1177: no destination, new data only in the temporary file.
        string temp = path + ".tmp";
        File.WriteAllText(temp, "new");
        ConfigurationFileIO.ReplaceOrRestore(temp, path);
        Check(File.ReadAllText(path) == "new" && !File.Exists(temp), "replacement data lost");
    }

    private static void ConcurrentIO(string path)
    {
        string[] values = [new('a', 8192), new('b', 8192)];
        File.WriteAllText(path, values[0]);
        Parallel.For(0, 64, i =>
        {
            Check(ConfigurationFileIO.WriteAllTextAtomic(path, values[i % 2]), "write failed");
            Check(values.Contains(ConfigurationFileIO.ReadAllText(path)), "partial read");
        });
    }

    private static void LockedFile(string path)
    {
        ConfigurationManager.EnableBackup = true;
        const string original = "{\"Language\":\"en\"}";
        File.WriteAllText(path, original);
        File.WriteAllText(path + ".bak", "backup");
        ConfigurationManager.Setup(path);
        Configurations.Language.Set("zh");
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Check(!ConfigurationFileIO.WriteAllTextAtomic(path, "new"), "locked file replaced");
            Check(!ConfigurationManager.Save(), "locked configuration saved");
        }
        Check(File.ReadAllText(path) == original && File.ReadAllText(path + ".bak") == "backup", "data lost");
        Check(Directory.GetFiles(Path.GetDirectoryName(path)!).Length == 2, "temporary file leaked");
    }

    private static void UnixPermissions(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        File.WriteAllText(path, "old");
        File.SetUnixFileMode(path, mode);
        Check(ConfigurationFileIO.WriteAllTextAtomic(path, "new"), "replace failed");
        Check(File.GetUnixFileMode(path) == mode, $"mode changed to {File.GetUnixFileMode(path)}");
    }
}
