using System.Text.Json;
using EwonSqlInjector.Configuration;

namespace EwonSqlInjector.Services;

public sealed class DatabaseSettingsService
{
    private readonly string _settingsDirectory;
    private readonly string _settingsFile;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public DatabaseSettingsService()
    {
        _settingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EwonSqlInjector");

        _settingsFile = Path.Combine(
            _settingsDirectory,
            "database-settings.json");
    }

    public DatabaseSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsFile))
                return new DatabaseSettings();

            string json = File.ReadAllText(_settingsFile);

            DatabaseSettings? settings =
                JsonSerializer.Deserialize<DatabaseSettings>(json, JsonOptions);

            return Normalize(settings ?? new DatabaseSettings());
        }
        catch
        {
            // A corrupt optional UI-settings file must never prevent the
            // injector itself from starting.
            return new DatabaseSettings();
        }
    }

    public void Save(DatabaseSettings settings)
    {
        Directory.CreateDirectory(_settingsDirectory);

        DatabaseSettings normalized = Normalize(settings);

        string json =
            JsonSerializer.Serialize(normalized, JsonOptions);

        File.WriteAllText(_settingsFile, json);
    }

    public string SettingsFilePath => _settingsFile;

    private static DatabaseSettings Normalize(DatabaseSettings settings)
    {
        settings.SavedDatabases =
            settings.SavedDatabases
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

        settings.HiddenDatabases =
            settings.HiddenDatabases
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

        settings.LastSelectedTables =
            new Dictionary<string, string>(
                settings.LastSelectedTables
                    .Where(x =>
                        !string.IsNullOrWhiteSpace(x.Key) &&
                        !string.IsNullOrWhiteSpace(x.Value))
                    .ToDictionary(
                        x => x.Key.Trim(),
                        x => x.Value.Trim(),
                        StringComparer.OrdinalIgnoreCase),
                StringComparer.OrdinalIgnoreCase);

        return settings;
    }
}
