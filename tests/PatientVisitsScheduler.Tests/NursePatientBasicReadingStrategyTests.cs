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
            sheet.Cell("A1").Value = "Id";
            sheet.Cell("B1").Value = "Name";
            sheet.Cell("C1").Value = "WeeklyMinutes";
            sheet.Cell("D1").Value = "Mon";
            sheet.Cell("E1").Value = "Tue";
            sheet.Cell("F1").Value = "Wed";
            sheet.Cell("G1").Value = "Thu";
            sheet.Cell("H1").Value = "Fri";
            sheet.Cell("J1").Value = "Id";
            sheet.Cell("K1").Value = "Name";
            sheet.Cell("L1").Value = "TotalMinutes";
            sheet.Cell("M1").Value = "MinVisits";

            sheet.Cell("A2").Value = 10;
            sheet.Cell("B2").Value = "Ada";
            sheet.Cell("C2").Value = 240;
            sheet.Cell("D2").Value = "x";
            sheet.Cell("F2").Value = "x";
            sheet.Cell("J2").Value = 20;
            sheet.Cell("K2").Value = "Ben";
            sheet.Cell("L2").Value = 60;
            sheet.Cell("M2").Value = 2;

            workbook.SaveAs(_workbookPath);
        }

        var input = new NursePatientBasicReadingStrategy().Read(_workbookPath);

        var nurse = Assert.Single(input.Nurses);
        Assert.Equal(10, nurse.Id.Value);
        Assert.Equal(AppData.WorkDaysPerWeek, nurse.AvailableDays.Length);
        Assert.Equal([true, false, true, false, false], nurse.AvailableDays);
        var patient = Assert.Single(input.Patients);
        Assert.Equal(20, patient.Id.Value);
        Assert.Equal("Ben", patient.PatientName);
    }

    [Fact]
    public void Read_InvalidAvailability_ReportsWorksheetAndCell()
    {
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.Worksheets.Add("Input");
            sheet.Cell("A2").Value = 1;
            sheet.Cell("B2").Value = "Ada";
            sheet.Cell("C2").Value = 240;
            sheet.Cell("D2").Value = "sometimes";
            sheet.Cell("J2").Value = 2;
            sheet.Cell("K2").Value = "Ben";
            sheet.Cell("L2").Value = 60;
            sheet.Cell("M2").Value = 1;
            workbook.SaveAs(_workbookPath);
        }

        var exception = Assert.Throws<InvalidDataException>(
            () => new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains("worksheet 'Input', cell D2", exception.Message);
    }

    public void Dispose()
    {
        if (File.Exists(_workbookPath))
        {
            File.Delete(_workbookPath);
        }
    }
}
