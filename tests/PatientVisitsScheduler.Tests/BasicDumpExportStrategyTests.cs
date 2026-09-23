using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Excel.Strategies;

namespace PatientVisitsScheduler.Tests;

public sealed class BasicDumpExportStrategyTests : IDisposable
{
    private readonly string _workbookPath = Path.Combine(Path.GetTempPath(), $"schedule-{Guid.NewGuid():N}.xlsx");

    [Fact]
    public void CreateNew_WritesMetadataHeadersAndVisitsInDisplayOrder()
    {
        var strategy = new BasicDumpExportStrategy();
        var weekStart = new DateOnly(2026, 1, 5);
        var schedule = CreateUnsortedSchedule();

        strategy.CreateNew(_workbookPath, schedule, new ExportOptions(weekStart));

        using var workbook = new XLWorkbook(_workbookPath);
        var sheet = workbook.Worksheet("Schedule");

        Assert.Equal("Week Start Date (Monday):", sheet.Cell("A1").GetString());
        Assert.Equal(weekStart.ToDateTime(TimeOnly.MinValue), sheet.Cell("B1").GetDateTime());
        Assert.Equal("Nurse Name", sheet.Cell("A3").GetString());
        Assert.Equal("Workday Index (0-4)", sheet.Cell("B3").GetString());
        Assert.Equal("Date", sheet.Cell("C3").GetString());
        Assert.Equal("Start Time", sheet.Cell("D3").GetString());
        Assert.Equal("End Time", sheet.Cell("E3").GetString());
        Assert.Equal("Patient Name", sheet.Cell("F3").GetString());

        // The input is deliberately unsorted; the exported table is sorted by nurse, day, then time.
        AssertExportedVisit(sheet, 4, "Ada", 0, "$B$1+B4", "07:30", "08:30", "Cora");
        AssertExportedVisit(sheet, 5, "Ada", 1, "$B$1+B5", "09:00", "10:00", "Ben");
        AssertExportedVisit(sheet, 6, "Zoe", 0, "$B$1+B6", "08:00", "09:00", "Ben");
    }

    [Fact]
    public void CreateNew_WithEmptySchedule_WritesAValidCustomWorksheet()
    {
        var weekStart = new DateOnly(2026, 1, 5);

        new BasicDumpExportStrategy().CreateNew(
            _workbookPath,
            new ScheduleResult(false, [], []),
            new ExportOptions(weekStart, "No visits"));

        using var workbook = new XLWorkbook(_workbookPath);
        var sheet = workbook.Worksheet("No visits");

        Assert.Equal(weekStart.ToDateTime(TimeOnly.MinValue), sheet.Cell("B1").GetDateTime());
        Assert.Equal("Nurse Name", sheet.Cell("A3").GetString());
        Assert.Equal("Patient Name", sheet.Cell("F3").GetString());
        Assert.True(sheet.Cell("A4").IsEmpty());
    }

    [Fact]
    public void Edit_NewSheet_PreservesOtherWorksheets()
    {
        using (var workbook = new XLWorkbook())
        {
            workbook.Worksheets.Add("Input").Cell("A1").Value = "Keep this worksheet";
            workbook.SaveAs(_workbookPath);
        }

        var strategy = new BasicDumpExportStrategy();
        strategy.Edit(
            _workbookPath,
            CreateUnsortedSchedule(),
            new ExportOptions(new DateOnly(2026, 1, 5), "Schedule"));

        using var result = new XLWorkbook(_workbookPath);
        Assert.Equal(2, result.Worksheets.Count);
        Assert.Equal("Keep this worksheet", result.Worksheet("Input").Cell("A1").GetString());

        var schedule = result.Worksheet("Schedule");
        Assert.Equal("Week Start Date (Monday):", schedule.Cell("A1").GetString());
        Assert.Equal("Ada", schedule.Cell("A4").GetString());
    }

    [Fact]
    public void Edit_ExistingPreferredSheet_CreatesTheFirstAvailableSheetName()
    {
        using (var workbook = new XLWorkbook())
        {
            workbook.Worksheets.Add("Schedule");
            workbook.Worksheets.Add("Schedule (2)");
            workbook.SaveAs(_workbookPath);
        }

        new BasicDumpExportStrategy().Edit(
            _workbookPath,
            CreateUnsortedSchedule(),
            new ExportOptions(new DateOnly(2026, 1, 5), "Schedule"));

        using var result = new XLWorkbook(_workbookPath);
        Assert.Equal(3, result.Worksheets.Count);
        Assert.Equal("Ada", result.Worksheet("Schedule (3)").Cell("A4").GetString());
    }

    [Fact]
    public void Edit_MissingWorkbook_ThrowsFileNotFoundException()
    {
        var exception = Assert.Throws<FileNotFoundException>(() =>
            new BasicDumpExportStrategy().Edit(
                _workbookPath,
                new ScheduleResult(true, [], []),
                new ExportOptions(new DateOnly(2026, 1, 5))));

        Assert.Equal(_workbookPath, exception.FileName);
    }

    private static ScheduleResult CreateUnsortedSchedule()
    {
        var zoe = new NurseRequirements("Zoe", Time.FromHours(40), [true, true, true, true, true], 2);
        var ada = new NurseRequirements("Ada", Time.FromHours(40), [true, true, true, true, true], 1);
        var ben = new PatientRequirements("Ben", Time.FromHours(1), 1, 1);
        var cora = new PatientRequirements("Cora", Time.FromHours(1), 1, 2);

        return new ScheduleResult(
            true,
            [
                new ScheduledVisit(0, zoe, ben, Time.FromHours(8), Time.FromHours(1)),
                new ScheduledVisit(1, ada, ben, Time.FromHours(9), Time.FromHours(1)),
                new ScheduledVisit(0, ada, cora, Time.FromMinutes(450), Time.FromHours(1))
            ],
            []);
    }

    private static void AssertExportedVisit(
        IXLWorksheet sheet,
        int row,
        string nurse,
        int day,
        string dateFormula,
        string start,
        string end,
        string patient)
    {
        Assert.Equal(nurse, sheet.Cell(row, 1).GetString());
        Assert.Equal(day, sheet.Cell(row, 2).GetValue<int>());
        Assert.Equal(dateFormula, sheet.Cell(row, 3).FormulaA1);
        Assert.Equal(start, sheet.Cell(row, 4).GetString());
        Assert.Equal(end, sheet.Cell(row, 5).GetString());
        Assert.Equal(patient, sheet.Cell(row, 6).GetString());
    }

    public void Dispose()
    {
        if (File.Exists(_workbookPath))
        {
            File.Delete(_workbookPath);
        }
    }
}
