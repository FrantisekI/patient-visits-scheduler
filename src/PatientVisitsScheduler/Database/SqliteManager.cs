using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database.Strategies;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;

namespace PatientVisitsScheduler.Database;

/// <summary>
/// SQLite counterpart to <c>ExcelManager</c>. Its public read/write calls keep the
/// solver input and output workflow independent of the storage format.
/// </summary>
public sealed class SqliteManager
{
    public string FilePath { get; }
    public LoaderStrategyRegistry LoaderRegistry { get; }
    public ExportStrategyRegistry ExportRegistry { get; }

    public SqliteManager(
        string filePath,
        LoaderStrategyRegistry? loaderRegistry = null,
        ExportStrategyRegistry? exportRegistry = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
        LoaderRegistry = loaderRegistry ?? new LoaderStrategyRegistry();
        ExportRegistry = exportRegistry ?? new ExportStrategyRegistry();
    }

    /// <summary>Creates the SQLite schema when it does not already exist.</summary>
    public void InitializeDatabase() => new SqliteStorage(FilePath).InitializeDatabase();

    /// <summary>
    /// Stores input requirements for later reading and solving. This is intended for
    /// database administration/import code; normal scheduling uses <see cref="ReadInput"/>.
    /// </summary>
    public void SaveInput(List<NurseRequirements> nurses, List<PatientRequirements> patients) =>
        new SqliteStorage(FilePath).SaveData(nurses, patients);

    /// <summary>Reads nurses and patients using the selected SQLite reader.</summary>
    public (List<NurseRequirements> Nurses, List<PatientRequirements> Patients) ReadInput(
        string? sheetName = null,
        string strategyKey = "sqlite-read")
    {
        var input = LoaderRegistry.GetStrategy(strategyKey)
            .Read(FilePath, new ReaderOptions(sheetName));
        return (input.Nurses, input.Patients);
    }

    /// <summary>Exports a result, replacing the database's current scheduled visits.</summary>
    public void ExportSchedule(
        ScheduleResult schedule,
        string strategyKey = "sqlite-write",
        ExportOptions? options = null)
    {
        var strategy = ExportRegistry.GetStrategy(strategyKey);
        if (!strategy.SupportedEditExtensions.Contains(Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Strategy '{strategy.Key}' cannot edit '{FilePath}'. Supported extensions: {string.Join(", ", strategy.SupportedEditExtensions)}.");
        }

        strategy.Edit(FilePath, schedule, options ?? new ExportOptions(DateOnly.FromDateTime(DateTime.Today)));
    }

    public bool CanEdit(string strategyKey = "sqlite-write") =>
        ExportRegistry.GetStrategy(strategyKey).SupportedEditExtensions.Contains(
            Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads the schedule currently exported to this database.</summary>
    public List<ScheduledVisit> ReadSchedule() => new SqliteStorage(FilePath).LoadSchedule();
}
