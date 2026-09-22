using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Infrastructure.Exporting;

namespace PatientVisitsScheduler.Database.Strategies;

/// <summary>
/// SQLite export strategy. It writes a solver result to the database that
/// supplied its requirements.
/// </summary>
public sealed class SqliteScheduleWriter : IScheduleExportStrategy
{
    private readonly Func<string, IScheduleStore> _storeFactory;

    public SqliteScheduleWriter()
        : this(path => new SqliteStorage(path))
    {
    }

    internal SqliteScheduleWriter(Func<string, IScheduleStore> storeFactory)
    {
        _storeFactory = storeFactory;
    }

    public string Key => "sqlite-write";
    public string DisplayName => "SQLite scheduled visits";
    public string[] SupportedEditExtensions => [".db", ".sqlite", ".sqlite3"];
    public string? DefaultCreateExtension => null;

    public void Edit(string databasePath, ScheduleResult schedule, ExportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        ArgumentNullException.ThrowIfNull(schedule);

        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException($"SQLite database not found: '{databasePath}'.", databasePath);
        }

        _storeFactory(databasePath).ReplaceSchedule(schedule);
    }

    public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
    {
        throw new NotSupportedException(
            "A SQLite schedule export requires an existing database containing the nurses and patients it references.");
    }
}
