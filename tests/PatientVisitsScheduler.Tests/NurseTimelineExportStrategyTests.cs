using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

namespace PatientVisitsScheduler.Tests;

public sealed class NurseTimelineExportStrategyTests : IDisposable
{
    private readonly string _htmlPath = Path.Combine(Path.GetTempPath(), $"schedule-{Guid.NewGuid():N}.html");
    private readonly string _workbookPath = Path.Combine(Path.GetTempPath(), $"schedule-{Guid.NewGuid():N}.xlsx");

    [Fact]
    public void HtmlTimeline_CreatesOneTablePerNurseAndUsesColspanForVisits()
    {
        new HtmlNurseTimelineExportStrategy().CreateNew(
            _htmlPath,
            CreateSchedule(),
            new ExportOptions(new DateOnly(2026, 1, 5)));

        var html = File.ReadAllText(_htmlPath);

        Assert.Contains("<h2>Ada</h2>", html);
        Assert.Contains("<h2>Zoe</h2>", html);
        Assert.Contains("<th colspan=\"2\">07:00</th>", html);
        Assert.Contains("Cora &amp; Co.<br><small>07:30–08:30</small></td>", html);
        Assert.Contains("class=\"visit\" colspan=\"2\"", html);
        Assert.Contains("Mon<br>2026-01-05", html);
    }

    [Fact]
    public void ExcelTimeline_CreatesOneTableWithNurseGapsAndMergesMultiQuantileVisits()
    {
        new ExcelNurseTimelineExportStrategy().CreateNew(
            _workbookPath,
            CreateSchedule(),
            new ExportOptions(new DateOnly(2026, 1, 5)));

        using var workbook = new XLWorkbook(_workbookPath);
        var ada = workbook.Worksheet("Schedule");

        Assert.Single(workbook.Worksheets);
        Assert.Equal("07:00", ada.Cell("C4").GetString());
        Assert.Equal("07:30", ada.Cell("D4").GetString());
        Assert.Equal("Ada", ada.Cell("A5").GetString());
        Assert.Equal("2026-01-05 (Mon)", ada.Cell("B5").GetString());
        Assert.Equal("Cora & Co. (07:30–08:30)", ada.Cell("D5").GetString());
        Assert.Contains(ada.MergedRanges, range =>
            range.RangeAddress.FirstAddress.RowNumber == 5 &&
            range.RangeAddress.FirstAddress.ColumnNumber == 4 &&
            range.RangeAddress.LastAddress.ColumnNumber == 5);
        Assert.True(ada.Row(10).IsEmpty());
        Assert.Equal("Zoe", ada.Cell("A11").GetString());
    }

    [Fact]
    public void ExcelTimeline_Edit_UsesTheFirstAvailableSanitizedWorksheetName()
    {
        using (var workbook = new XLWorkbook())
        {
            workbook.Worksheets.Add("Team_Timeline").Cell("A1").Value = "Keep";
            workbook.Worksheets.Add("Team_Timeline (2)").Cell("A1").Value = "Keep too";
            workbook.SaveAs(_workbookPath);
        }

        new ExcelNurseTimelineExportStrategy().Edit(
            _workbookPath,
            CreateSchedule(),
            new ExportOptions(new DateOnly(2026, 1, 5), "Team/Timeline"));

        using var result = new XLWorkbook(_workbookPath);
        Assert.Equal(3, result.Worksheets.Count);
        Assert.Equal("Keep", result.Worksheet("Team_Timeline").Cell("A1").GetString());
        Assert.Equal("Keep too", result.Worksheet("Team_Timeline (2)").Cell("A1").GetString());
        var timeline = result.Worksheet("Team_Timeline (3)");
        Assert.Equal("Nurse schedule timeline", timeline.Cell("A1").GetString());
        Assert.Equal("Ada", timeline.Cell("A5").GetString());
    }

    private static ScheduleResult CreateSchedule()
    {
        var ada = new NurseRequirements("Ada", Time.FromHours(40), [true, true, true, true, true], 1);
        var zoe = new NurseRequirements("Zoe", Time.FromHours(40), [true, true, true, true, true], 2);
        var cora = new PatientRequirements("Cora & Co.", Time.FromHours(1), 1, 1);
        var ben = new PatientRequirements("Ben", Time.FromHours(1), 1, 2);

        return new ScheduleResult(true,
        [
            new ScheduledVisit(0, ada, cora, Time.FromMinutes(450), Time.FromHours(1)),
            new ScheduledVisit(1, ada, ben, Time.FromHours(9), Time.FromMinutes(30)),
            new ScheduledVisit(0, zoe, ben, Time.FromHours(8), Time.FromHours(1))
        ], []);
    }

    public void Dispose()
    {
        foreach (var path in new[] { _htmlPath, _workbookPath })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
