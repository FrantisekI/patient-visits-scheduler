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
        var requirements = readingStrategy.Read(FilePath);
        
        
        return (requirements.Nurses, requirements.Patients);
    }

    /// <summary>
    /// Exports the schedule solution to a new or updated worksheet in the workbook using the specified strategy.
    /// </summary>
    /// <param name="schedule">The schedule result to export.</param>
    /// <param name="strategyKey">Key of the export strategy to use.</param>
    /// <param name="options">Optional export settings.</param>
    /// <exception cref="FileNotFoundException">Thrown when FilePath does not exist.</exception>
    /// <exception cref="IOException">Thrown when writing to the file fails (e.g. file is locked or access is denied).</exception>
    public void ExportSchedule(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(
            WeekStartDate: GetCurrentWeekMonday()
        );

        var strategy = ExportRegistry.GetStrategy(strategyKey);

        if (!File.Exists(FilePath))
        {
            throw new FileNotFoundException($"Trying to write to '{FilePath}', file does not exist.", FilePath);
        }

        using var workbook = new XLWorkbook(FilePath);
        IXLWorksheet worksheet;
        if (workbook.TryGetWorksheet(options.SheetName, out var existingSheet))
        {
            // Clear all contents, formatting, conditional formats, and data validations
            // while keeping the sheet ID and position intact
            existingSheet.Clear(XLClearOptions.All);
            worksheet = existingSheet;
        }
        else
        {
            worksheet = workbook.Worksheets.Add(options.SheetName);
        }

        strategy.Export(worksheet, schedule, options);

        workbook.Save();
    }

    /// <summary>
    /// Exports the schedule to a newly created worksheet, preserving all existing worksheets.
    /// </summary>
    /// <param name="schedule">The schedule result to export.</param>
    /// <param name="strategyKey">Key of the export strategy to use.</param>
    /// <param name="options">Optional export settings. A unique worksheet name is derived from its sheet name.</param>
    public void ExportScheduleToNewWorksheet(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(WeekStartDate: GetCurrentWeekMonday());

        if (!File.Exists(FilePath))
        {
            throw new FileNotFoundException($"Trying to write to '{FilePath}', file does not exist.", FilePath);
        }

        using var workbook = new XLWorkbook(FilePath);
        var sheetName = GetAvailableWorksheetName(workbook, options.SheetName);
        var worksheet = workbook.Worksheets.Add(sheetName);

        ExportRegistry.GetStrategy(strategyKey).Export(worksheet, schedule, options with { SheetName = sheetName });
        workbook.Save();
    }

    /// <summary>
    /// Creates a new workbook containing the exported schedule.
    /// </summary>
    /// <param name="filePath">Destination path for the new workbook.</param>
    /// <param name="schedule">The schedule result to export.</param>
    /// <param name="strategyKey">Key of the export strategy to use.</param>
    /// <param name="options">Optional export settings.</param>
    public static void CreateWorkbookWithSchedule(
        string filePath,
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(WeekStartDate: GetCurrentWeekMonday());

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(options.SheetName);
        new ExportStrategyRegistry().GetStrategy(strategyKey).Export(worksheet, schedule, options);
        workbook.SaveAs(filePath);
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
