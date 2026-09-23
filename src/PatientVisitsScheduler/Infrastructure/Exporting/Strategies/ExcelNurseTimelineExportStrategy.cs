using ClosedXML.Excel;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

/// <summary>Creates one Excel nurse timeline worksheet, with one column per time quantile.</summary>
public sealed class ExcelNurseTimelineExportStrategy : IScheduleExportStrategy
{
    private static readonly int FirstSlot = AppData.MinWorkDayStart.ToSlot();
    private static readonly int LastSlot = AppData.MaxWorkDayEnd.ToSlot();

    public string Key => "excel-nurse-timeline";
    public string DisplayName => "Excel nurse timeline";
    public string[] SupportedEditExtensions => [".xlsx"];
    public string? DefaultCreateExtension => ".xlsx";

    public void Edit(string path, ScheduleResult schedule, ExportOptions options)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Trying to write to '{path}', file does not exist.", path);
        }

        using var workbook = new XLWorkbook(path);
        WriteTimeline(workbook.Worksheets.Add(GetAvailableWorksheetName(workbook, options.SheetName)), schedule, options);
        workbook.Save();
    }

    public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
    {
        using var workbook = new XLWorkbook();
        WriteTimeline(workbook.Worksheets.Add(options.SheetName), schedule, options);
        workbook.SaveAs(path);
    }

    private static void WriteTimeline(IXLWorksheet worksheet, ScheduleResult schedule, ExportOptions options)
    {
        var nurseGroups = schedule.Visits.GroupBy(visit => visit.Nurse).OrderBy(group => group.Key.NurseName).ToList();
        worksheet.Cell(1, 1).Value = "Nurse schedule timeline";
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(2, 1).Value = $"Week starts: {options.WeekStartDate:yyyy-MM-dd}";
        WriteHeader(worksheet);

        if (nurseGroups.Count == 0)
        {
            worksheet.Cell(5, 1).Value = "No visits were scheduled.";
            return;
        }

        var firstNurseRow = 5;
        foreach (var nurseVisits in nurseGroups)
        {
            WriteNurseRows(worksheet, firstNurseRow, nurseVisits.Key.NurseName, nurseVisits, options);
            firstNurseRow += AppData.WorkDaysPerWeek + 1;
        }

        worksheet.Columns(3, LastSlot - FirstSlot + 2).Width = 5;
        worksheet.Columns(1, 2).AdjustToContents();
        worksheet.SheetView.FreezeRows(4);
        worksheet.SheetView.FreezeColumns(2);
    }

    private static void WriteHeader(IXLWorksheet worksheet)
    {
        worksheet.Cell(4, 1).Value = "Nurse";
        worksheet.Cell(4, 2).Value = "Day";
        worksheet.Range(4, 1, 4, 2).Style.Font.Bold = true;
        worksheet.Range(4, 1, 4, 2).Style.Fill.BackgroundColor = XLColor.LightGray;

        for (var slot = FirstSlot; slot < LastSlot; slot++)
        {
            var cell = worksheet.Cell(4, slot - FirstSlot + 3);
            cell.Value = Time.FromSlot(slot).ToString();
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
    }

    private static void WriteNurseRows(IXLWorksheet worksheet, int firstRow, string nurseName, IEnumerable<ScheduledVisit> visits, ExportOptions options)
    {
        var lastRow = firstRow + AppData.WorkDaysPerWeek - 1;
        var nurseRange = worksheet.Range(firstRow, 1, lastRow, 1);
        nurseRange.Merge();
        nurseRange.FirstCell().Value = nurseName;
        nurseRange.Style.Font.Bold = true;
        nurseRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        nurseRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        for (var day = 0; day < AppData.WorkDaysPerWeek; day++)
        {
            var row = firstRow + day;
            worksheet.Cell(row, 2).Value = options.WeekStartDate.AddDays(day).ToString("yyyy-MM-dd (ddd)");
            worksheet.Cell(row, 2).Style.Font.Bold = true;

            foreach (var visit in visits.Where(visit => visit.Day == day).OrderBy(visit => visit.StartTime))
            {
                var firstColumn = visit.StartTime.ToSlot() - FirstSlot + 3;
                var lastColumn = visit.EndTime.ToSlot() - FirstSlot + 2;
                var range = worksheet.Range(row, firstColumn, row, lastColumn);
                if (firstColumn != lastColumn)
                {
                    range.Merge();
                }

                range.FirstCell().Value = $"{visit.Patient.PatientName} ({visit.StartTime}–{visit.EndTime})";
                range.Style.Fill.BackgroundColor = XLColor.LightBlue;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }

            worksheet.Row(row).Height = 32;
        }
    }

    private static string GetAvailableWorksheetName(XLWorkbook workbook, string nurseName)
    {
        var sanitized = string.Concat(nurseName.Select(character => "[]:*?/\\".Contains(character) ? '_' : character));
        var baseName = string.IsNullOrWhiteSpace(sanitized) ? "Nurse" : sanitized[..Math.Min(sanitized.Length, 31)];
        if (!workbook.TryGetWorksheet(baseName, out _))
        {
            return baseName;
        }

        for (var suffix = 2; ; suffix++)
        {
            var suffixText = $" ({suffix})";
            var candidate = baseName[..Math.Min(baseName.Length, 31 - suffixText.Length)] + suffixText;
            if (!workbook.TryGetWorksheet(candidate, out _))
            {
                return candidate;
            }
        }
    }
}
