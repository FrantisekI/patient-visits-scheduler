using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Infrastructure.FileReading;

namespace PatientVisitsScheduler.Database.Strategies;

/// <summary>
/// Loads scheduling requirements from the normalized SQLite schema.
/// </summary>
public sealed class SqliteScheduleInputLoaderStrategy : IScheduleInputLoaderStrategy
{
    private readonly Func<string, IScheduleStore> _storeFactory;

    public SqliteScheduleInputLoaderStrategy()
        : this(path => new SqliteStorage(path))
    {
    }

    internal SqliteScheduleInputLoaderStrategy(Func<string, IScheduleStore> storeFactory)
    {
        _storeFactory = storeFactory;
    }

    public string Key => "sqlite-read";
    public string DisplayName => "SQLite schedule input";
    public string[] SupportedExtensions => [".db", ".sqlite", ".sqlite3"];

    public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"SQLite database not found: '{filePath}'.", filePath);
        }

        var extension = Path.GetExtension(filePath);
        if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Unsupported database extension for '{filePath}'. " +
                $"Supported extensions: {string.Join(", ", SupportedExtensions)}.");
        }

        return _storeFactory(filePath).ReadInput();
    }
}
