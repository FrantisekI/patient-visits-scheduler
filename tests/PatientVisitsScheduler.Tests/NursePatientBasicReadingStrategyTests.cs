using ClosedXML.Excel;
using PatientVisitsScheduler.Infrastructure.FileReading.Strategies;

namespace PatientVisitsScheduler.Tests;

public sealed class NursePatientBasicReadingStrategyTests : IDisposable
{
    private readonly string _workbookPath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.xlsx");

    [Fact]
    public void Read_UsesOnlyConfiguredWorkdaysForAvailabilityAndPatientColumns()
    {
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.Worksheets.Add("Input");
            sheet.Cell("A1").Value = "Name";
            sheet.Cell("B1").Value = "WeeklyMinutes";
            sheet.Cell("C1").Value = "Mon";
            sheet.Cell("D1").Value = "Tue";
            sheet.Cell("E1").Value = "Wed";
            sheet.Cell("F1").Value = "Thu";
            sheet.Cell("G1").Value = "Fri";
            sheet.Cell("I1").Value = "Name";
            sheet.Cell("J1").Value = "TotalMinutes";
            sheet.Cell("K1").Value = "MinVisits";

            sheet.Cell("A2").Value = "Ada";
            sheet.Cell("B2").Value = 240;
            sheet.Cell("C2").Value = "x";
            sheet.Cell("E2").Value = "x";
            sheet.Cell("H2").Value = "x"; // Legacy Saturday column: intentionally ignored.
            sheet.Cell("I2").Value = "Ben";
            sheet.Cell("J2").Value = 60;
            sheet.Cell("K2").Value = 2;

            workbook.SaveAs(_workbookPath);
        }

        var input = new NursePatientBasicReadingStrategy().Read(_workbookPath);

        var nurse = Assert.Single(input.Nurses);
        Assert.Equal(AppData.WorkDaysPerWeek, nurse.AvailableDays.Length);
        Assert.Equal([true, false, true, false, false], nurse.AvailableDays);
        Assert.Equal("Ben", Assert.Single(input.Patients).PatientName);
    }

    public void Dispose()
    {
        if (File.Exists(_workbookPath))
        {
            File.Delete(_workbookPath);
        }
    }
}
