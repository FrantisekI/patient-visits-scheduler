using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel.Strategies;

namespace PatientVisitsScheduler.Excel;

/// <summary>
/// Manages Excel read and export operations for a specific workbook file.
/// </summary>
public class ExcelManager
{
    public string FilePath { get; }
    public ExportStrategyRegistry Registry { get; }

    public ExcelManager(string filePath, ExportStrategyRegistry? registry = null)
    {
        FilePath = filePath;
        Registry = registry ?? new ExportStrategyRegistry();
    }

    /// <summary>
    /// Reads nurse and patient requirements from the Excel workbook.
    /// </summary>
    public (List<NurseRequirements> Nurses, List<PatientRequirements> Patients) ReadInput(string? sheetName = null)
    {
        return ExcelReader.ReadFile(FilePath, sheetName);
    }

    /// <summary>
    /// Exports the schedule solution to a new or updated worksheet in the workbook using the specified strategy.
    /// </summary>
    public void ExportSchedule(
        ScheduleResult schedule,
        string strategyKey = "basic-dump",
        ExportOptions? options = null)
    {
        options ??= new ExportOptions(
            WeekStartDate: DateOnly.FromDateTime(DateTime.Today)
        );

        var strategy = Registry.GetStrategy(strategyKey);

        XLWorkbook workbook; 
        if (File.Exists(FilePath))
        {
            workbook = new XLWorkbook(FilePath);
        }
        else
        {
            throw new IOException($"Trying to write to {FilePath}, file does not exist");
        }

        var worksheet = workbook.Worksheets.Add(options.SheetName);
        strategy.Export(worksheet, schedule, options);

        workbook.SaveAs(FilePath);
    }
}

