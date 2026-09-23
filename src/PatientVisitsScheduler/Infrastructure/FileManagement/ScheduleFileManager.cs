using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;

namespace PatientVisitsScheduler.Infrastructure.FileManagement;

/// <summary>
/// Manages reading schedule requirements and exporting schedule results for a file.
/// The selected strategies determine the supported file formats and any
/// format-specific behavior.
/// </summary>
public class ScheduleFileManager
{
    public string FilePath { get; }
    public ExportStrategyRegistry ExportRegistry { get; }
    public LoaderStrategyRegistry LoaderRegistry { get; }

    public ScheduleFileManager(
        string filePath,
        ExportStrategyRegistry? exportRegistry = null,
        LoaderStrategyRegistry? loaderRegistry = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
        ExportRegistry = exportRegistry ?? new ExportStrategyRegistry();
        LoaderRegistry = loaderRegistry ?? new LoaderStrategyRegistry();
    }

    /// <summary>Reads nurse and patient requirements using the selected strategy.</summary>
    public (List<NurseRequirements> Nurses, List<PatientRequirements> Patients) ReadInput(
        string? sheetName = null,
        string strategyKey = "basic-read")
    {
        var requirements = LoaderRegistry.GetStrategy(strategyKey)
            .Read(FilePath, new ReaderOptions(sheetName));
        return (requirements.Nurses, requirements.Patients);
    }

    /// <summary>Exports the schedule using the selected strategy.</summary>
    public void ExportSchedule(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(WeekStartDate: GetCurrentWeekMonday());

        var strategy = ExportRegistry.GetStrategy(strategyKey);
        EnsureCanEdit(strategy);

        if (!File.Exists(FilePath))
        {
            throw new FileNotFoundException($"Trying to write to '{FilePath}', file does not exist.", FilePath);
        }

        strategy.Edit(FilePath, schedule, options);
    }

    /// <summary>Creates a new file containing the exported schedule.</summary>
    public void CreateFileWithSchedule(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(WeekStartDate: GetCurrentWeekMonday());
        var strategy = ExportRegistry.GetStrategy(strategyKey);
        if (strategy.DefaultCreateExtension is null)
        {
            throw new NotSupportedException($"Strategy '{strategyKey}' cannot create a new file.");
        }

        EnsureCanCreate(strategy);

        strategy.CreateNew(FilePath, schedule, options);
    }

    public bool CanEdit(string strategyKey = "basic-dump") =>
        ExportRegistry.GetStrategy(strategyKey).SupportedEditExtensions.Contains(
            Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase);

    private void EnsureCanEdit(IScheduleExportStrategy strategy)
    {
        if (!strategy.SupportedEditExtensions.Contains(Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Strategy '{strategy.Key}' cannot edit '{FilePath}'. Supported extensions: {string.Join(", ", strategy.SupportedEditExtensions)}.");
        }
    }

    private void EnsureCanCreate(IScheduleExportStrategy strategy)
    {
        var supportedExtensions = strategy.SupportedEditExtensions
            .Append(strategy.DefaultCreateExtension!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (!supportedExtensions.Contains(Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Strategy '{strategy.Key}' cannot create '{FilePath}'. " +
                $"Supported extensions: {string.Join(", ", supportedExtensions)}.");
        }
    }

    private static DateOnly GetCurrentWeekMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-daysSinceMonday);
    }
}
