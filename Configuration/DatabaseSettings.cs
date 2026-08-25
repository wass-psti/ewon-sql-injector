namespace EwonSqlInjector.Configuration;

public sealed class DatabaseSettings
{
    public List<string> SavedDatabases { get; set; } = [];
    public List<string> HiddenDatabases { get; set; } = [];

    public string? LastSelectedDatabase { get; set; }

    // Remembers the last table used for each database name.
    public Dictionary<string, string> LastSelectedTables { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);
}
