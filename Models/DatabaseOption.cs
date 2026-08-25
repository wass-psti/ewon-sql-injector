namespace EwonSqlInjector.Models;

public sealed class DatabaseOption
{
    public string Name { get; init; } = string.Empty;
    public bool IsDetected { get; init; }
    public bool IsSaved { get; init; }

    public override string ToString() => Name;
}
