using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;

namespace PatientVisitsScheduler.Excel.Strategies;

public class BasicDumpExportStrategy : IScheduleExportStrategy
{
    public string Key => "basic-dump";
    public string DisplayName => "Basic Dump (Nurse, Day, Date, Time, Patient)";

    private static void WriteWorksheet(IXLWorksheet worksheet, ScheduleResult schedule, ExportOptions options)
    {
        // 1. Header Metadata: Week Start Date
        worksheet.Cell("A1").Value = "Week Start Date (Monday):";
        worksheet.Cell("A1").Style.Font.Bold = true;
        
        var dateCell = worksheet.Cell("B1");
        dateCell.Value = options.WeekStartDate.ToDateTime(TimeOnly.MinValue);
        dateCell.Style.DateFormat.Format = "yyyy-MM-dd";
        dateCell.Style.Font.Bold = true;

        // 2. Table Column Headers
        int headerRow = 3;
        worksheet.Cell(headerRow, 1).Value = "Nurse Name";
        worksheet.Cell(headerRow, 2).Value = $"Workday Index (0-{AppData.WorkDaysPerWeek - 1})";
        worksheet.Cell(headerRow, 3).Value = "Date";
        worksheet.Cell(headerRow, 4).Value = "Start Time";
        worksheet.Cell(headerRow, 5).Value = "End Time";
        worksheet.Cell(headerRow, 6).Value = "Patient Name";

        var headerRange = worksheet.Range(headerRow, 1, headerRow, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        // 3. Sort visits by Nurse Name -> Day -> StartTime
        var sortedVisits = schedule.Visits
            .OrderBy(v => v.Nurse.NurseName)
            .ThenBy(v => v.Day)
            .ThenBy(v => v.StartTime);

        // 4. Fill Data Rows
        int currentRow = headerRow + 1;
        foreach (var visit in sortedVisits)
        {
            worksheet.Cell(currentRow, 1).Value = visit.Nurse.NurseName;
            worksheet.Cell(currentRow, 2).Value = visit.Day;

            // Date calculated via Excel formula referencing $B$1 + Day offset
            var calcDateCell = worksheet.Cell(currentRow, 3);
            calcDateCell.FormulaA1 = $"$B$1+B{currentRow}";
            calcDateCell.Style.DateFormat.Format = "yyyy-MM-dd (ddd)";

            worksheet.Cell(currentRow, 4).Value = visit.StartTime.ToString();
            worksheet.Cell(currentRow, 5).Value = visit.EndTime.ToString();
            worksheet.Cell(currentRow, 6).Value = visit.Patient.PatientName;

            currentRow++;
        }

        worksheet.Columns().AdjustToContents();
    }

    public void Edit(string path, ScheduleResult schedule, ExportOptions options)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Trying to write to '{path}', file does not exist.", path);
        }

        using var workbook = new XLWorkbook(path);
        var sheetName = GetAvailableWorksheetName(workbook, options.SheetName);
        var worksheet = workbook.Worksheets.Add(sheetName);
        
        WriteWorksheet(worksheet, schedule, options);

        workbook.Save();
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

    public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(options.SheetName);

        WriteWorksheet(worksheet, schedule, options);
        workbook.SaveAs(path);
    }

    public string[] SupportedEditExtensions => [".xlsx"];
    public string? DefaultCreateExtension => ".xlsx";
}
