using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel.Strategies;
using PatientVisitsScheduler.Infrastructure;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;

namespace PatientVisitsScheduler.Excel;

/// <summary>
/// Manages Excel read and export operations for a specific workbook file.
/// </summary>
public class ExcelManager
{
    public string FilePath { get; }
    public ExportStrategyRegistry ExportRegistry { get; }
    public LoaderStrategyRegistry LoaderRegistry { get; }

    public ExcelManager(string filePath, ExportStrategyRegistry? registry = null,  LoaderStrategyRegistry? registryRegistry = null)
    {
        FilePath = filePath;
        ExportRegistry = registry ?? new ExportStrategyRegistry();
        LoaderRegistry = registryRegistry ?? new LoaderStrategyRegistry();
    }

    /// <summary>
    /// Reads nurse and patient requirements from the Excel workbook.
    /// </summary>
    /// <param name="sheetName">Optional name of the worksheet to read.</param>
    /// <param name="strategyKey">Name of strategy used to read from file.</param>
    /// <returns>A tuple containing lists of nurse requirements and patient requirements.</returns>
    /// <exception cref="FileNotFoundException">Thrown when FilePath does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when Excel data structure or content cannot be parsed.</exception>
    /// <exception cref="IOException">Thrown on I/O failure while reading the file.</exception>
    public (List<NurseRequirements> Nurses, List<PatientRequirements> Patients) ReadInput(string? sheetName = null, string strategyKey =  "basic-read")
    {
        IScheduleInputLoaderStrategy readingStrategy = LoaderRegistry.GetStrategy(strategyKey);
        var requirements = readingStrategy.Read(FilePath, new ReaderOptions(sheetName));
        
        
        return (requirements.Nurses, requirements.Patients);
    }

    /// <summary>
    /// Exports the schedule to a newly created worksheet, preserving all existing worksheets.
    /// </summary>
    /// <param name="schedule">The schedule result to export.</param>
    /// <param name="strategyKey">Key of the export strategy to use.</param>
    /// <param name="options">Optional export settings. A unique worksheet name is derived from its sheet name.</param>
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

        string sheetName;
        using (var workbook = new XLWorkbook(FilePath))
        {
            sheetName = GetAvailableWorksheetName(workbook, options.SheetName);
        }

        strategy.Edit(FilePath, schedule, options with { SheetName = sheetName });
    }

    /// <summary>
    /// Creates a new workbook containing the exported schedule.
    /// </summary>
    /// <param name="schedule">The schedule result to export.</param>
    /// <param name="strategyKey">Key of the export strategy to use.</param>
    /// <param name="options">Optional export settings.</param>
    public void CreateWorkbookWithSchedule(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(WeekStartDate: GetCurrentWeekMonday());
        var strategy = ExportRegistry.GetStrategy(strategyKey);
        if (strategy.DefaultCreateExtension is null)
        {
            throw new NotSupportedException($"Strategy '{strategyKey}' cannot create a new workbook.");
        }

        strategy.CreateNew(FilePath, schedule, options);
    }

    public bool CanEdit(string strategyKey = "basic-dump")
    {
        var strategy = ExportRegistry.GetStrategy(strategyKey);
        return strategy.SupportedEditExtensions.Contains(
            Path.GetExtension(FilePath),
            StringComparer.OrdinalIgnoreCase);
    }

    private void EnsureCanEdit(IScheduleExportStrategy strategy)
    {
        if (!strategy.SupportedEditExtensions.Contains(Path.GetExtension(FilePath), StringComparer.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Strategy '{strategy.Key}' cannot edit '{FilePath}'. Supported extensions: {string.Join(", ", strategy.SupportedEditExtensions)}.");
        }
    }

    private static string GetAvailableWorksheetName(XLWorkbook workbook, string preferredName)
    {
        if (!workbook.TryGetWorksheet(preferredName, out _))
        {
            return preferredName;
        }

        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{preferredName} ({suffix})";
            if (!workbook.TryGetWorksheet(candidate, out _))
            {
                return candidate;
            }
        }
    }

    /// <summary>
    /// Gets the Monday that starts the current calendar week.
    /// </summary>
    private static DateOnly GetCurrentWeekMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-daysSinceMonday);
    }
}
