using ClosedXML.Excel;
using PatientVisitsScheduler.Infrastructure.FileReading;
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

    [Fact]
    public void Read_WithoutSheetName_UsesTheLastWorksheet()
    {
        using (var workbook = new XLWorkbook())
        {
            var earlierSheet = workbook.Worksheets.Add("Earlier");
            earlierSheet.Cell("A2").Value = 1;
            earlierSheet.Cell("B2").Value = "Earlier nurse";
            earlierSheet.Cell("C2").Value = 60;
            earlierSheet.Cell("D2").Value = "x";
            earlierSheet.Cell("J2").Value = 1;
            earlierSheet.Cell("K2").Value = "Earlier patient";
            earlierSheet.Cell("L2").Value = 60;
            earlierSheet.Cell("M2").Value = 1;

            var lastSheet = workbook.Worksheets.Add("Last");
            lastSheet.Cell("A2").Value = 2;
            lastSheet.Cell("B2").Value = "Last nurse";
            lastSheet.Cell("C2").Value = 120;
            lastSheet.Cell("E2").Value = "x";
            lastSheet.Cell("J2").Value = 2;
            lastSheet.Cell("K2").Value = "Last patient";
            lastSheet.Cell("L2").Value = 120;
            lastSheet.Cell("M2").Value = 2;

            workbook.SaveAs(_workbookPath);
        }

        var input = new NursePatientBasicReadingStrategy().Read(_workbookPath);

        var nurse = Assert.Single(input.Nurses);
        Assert.Equal(2, nurse.Id.Value);
        Assert.Equal("Last nurse", nurse.NurseName);
        Assert.Equal([false, true, false, false, false], nurse.AvailableDays);

        var patient = Assert.Single(input.Patients);
        Assert.Equal(2, patient.Id.Value);
        Assert.Equal("Last patient", patient.PatientName);
        Assert.Equal(120, patient.MinVisitsTimePerWeek.TotalMinutes);
        Assert.Equal(2, patient.MinVisitsCount);
    }

    [Fact]
    public void Read_WithExistingSheetName_UsesThatWorksheetInsteadOfTheLastOne()
    {
        using (var workbook = new XLWorkbook())
        {
            var requestedSheet = workbook.Worksheets.Add("Requested");
            requestedSheet.Cell("A2").Value = 10;
            requestedSheet.Cell("B2").Value = "Requested nurse";
            requestedSheet.Cell("C2").Value = 60;
            requestedSheet.Cell("D2").Value = "x";
            requestedSheet.Cell("J2").Value = 10;
            requestedSheet.Cell("K2").Value = "Requested patient";
            requestedSheet.Cell("L2").Value = 60;
            requestedSheet.Cell("M2").Value = 1;

            var lastSheet = workbook.Worksheets.Add("Last");
            lastSheet.Cell("A2").Value = 20;
            lastSheet.Cell("B2").Value = "Last nurse";
            lastSheet.Cell("C2").Value = 120;
            lastSheet.Cell("D2").Value = "x";
            lastSheet.Cell("J2").Value = 20;
            lastSheet.Cell("K2").Value = "Last patient";
            lastSheet.Cell("L2").Value = 120;
            lastSheet.Cell("M2").Value = 2;

            workbook.SaveAs(_workbookPath);
        }

        var input = new NursePatientBasicReadingStrategy().Read(
            _workbookPath,
            new ReaderOptions("Requested"));

        var nurse = Assert.Single(input.Nurses);
        Assert.Equal(10, nurse.Id.Value);
        Assert.Equal("Requested nurse", nurse.NurseName);

        var patient = Assert.Single(input.Patients);
        Assert.Equal(10, patient.Id.Value);
        Assert.Equal("Requested patient", patient.PatientName);
        Assert.Equal(1, patient.MinVisitsCount);
    }

    [Fact]
    public void Read_WithMissingSheetName_ReportsTheRequestedWorksheet()
    {
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.Worksheets.Add("Input");
            sheet.Cell("A2").Value = 1;
            sheet.Cell("B2").Value = "Ada";
            sheet.Cell("C2").Value = 60;
            sheet.Cell("D2").Value = "x";
            sheet.Cell("J2").Value = 1;
            sheet.Cell("K2").Value = "Ben";
            sheet.Cell("L2").Value = 60;
            sheet.Cell("M2").Value = 1;
            workbook.SaveAs(_workbookPath);
        }

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(
                _workbookPath,
                new ReaderOptions("Does not exist")));

        Assert.Contains("Worksheet 'Does not exist' was not found", exception.Message);
    }

    [Fact]
    public void Read_WithMissingFile_ThrowsFileNotFoundException()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.xlsx");

        var exception = Assert.Throws<FileNotFoundException>(() =>
            new NursePatientBasicReadingStrategy().Read(missingPath));

        Assert.Equal(missingPath, exception.FileName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Read_WithBlankPath_ThrowsArgumentException(string? path)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            new NursePatientBasicReadingStrategy().Read(path!));

        Assert.Equal("filePath", exception.ParamName);
    }

    [Fact]
    public void Read_WithUnsupportedExistingExtension_ThrowsInvalidDataException()
    {
        var unsupportedPath = Path.ChangeExtension(_workbookPath, ".xls");
        try
        {
            File.WriteAllText(unsupportedPath, "Not an xlsx workbook");

            var exception = Assert.Throws<InvalidDataException>(() =>
                new NursePatientBasicReadingStrategy().Read(unsupportedPath));

            Assert.Contains("Unsupported workbook extension", exception.Message);
        }
        finally
        {
            File.Delete(unsupportedPath);
        }
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("0", false)]
    [InlineData("FALSE", false)]
    [InlineData("No", false)]
    [InlineData("ne", false)]
    [InlineData("1", true)]
    [InlineData("TRUE", true)]
    [InlineData("x", true)]
    [InlineData("Yes", true)]
    [InlineData("ano", true)]
    public void Read_AcceptsEverySupportedAvailabilityValue(string availability, bool expectedAvailability)
    {
        SaveValidWorkbook(sheet => sheet.Cell("D2").Value = availability);

        var input = new NursePatientBasicReadingStrategy().Read(_workbookPath);

        Assert.Equal(expectedAvailability, Assert.Single(input.Nurses).AvailableDays[0]);
    }

    [Theory]
    [InlineData("A2", "-1", "Nurse ID")]
    [InlineData("B2", "   ", "Nurse name")]
    [InlineData("C2", "0", "Weekly minutes")]
    [InlineData("J2", "-1", "Patient ID")]
    [InlineData("K2", "   ", "Patient name")]
    [InlineData("L2", "0", "Total minutes")]
    [InlineData("M2", "0", "Minimum visits")]
    public void Read_InvalidRequiredValue_ReportsTheFieldAndCell(
        string cellAddress,
        string invalidValue,
        string fieldName)
    {
        SaveValidWorkbook(sheet => sheet.Cell(cellAddress).Value = invalidValue);

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains($"cell {cellAddress}", exception.Message);
        Assert.Contains(fieldName, exception.Message);
    }

    [Theory]
    [InlineData(true, "A3", "Duplicate nurse ID")]
    [InlineData(false, "J3", "Duplicate patient ID")]
    public void Read_DuplicateEntityId_IsRejected(bool duplicateNurse, string idCell, string expectedMessage)
    {
        SaveValidWorkbook(sheet =>
        {
            if (duplicateNurse)
            {
                sheet.Cell(idCell).Value = 1;
                sheet.Cell("B3").Value = "Second nurse";
                sheet.Cell("C3").Value = 60;
            }
            else
            {
                sheet.Cell(idCell).Value = 1;
                sheet.Cell("K3").Value = "Second patient";
                sheet.Cell("L3").Value = 60;
                sheet.Cell("M3").Value = 1;
            }
        });

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains(expectedMessage, exception.Message);
    }

    [Theory]
    [InlineData("B3", "nurse")]
    [InlineData("K3", "patient")]
    public void Read_PartialRowAfterTheFirstBlankId_IsRejected(string populatedCell, string entityName)
    {
        SaveValidWorkbook(sheet => sheet.Cell(populatedCell).Value = "Unexpected data");

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains($"{entityName} ID is required", exception.Message);
    }

    [Theory]
    [InlineData("A2:H2", "nurse")]
    [InlineData("J2:M2", "patient")]
    public void Read_WithoutAnyNurseOrPatientRows_IsRejected(string rangeToClear, string entityName)
    {
        SaveValidWorkbook(sheet => sheet.Range(rangeToClear).Clear());

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains($"at least one {entityName} row", exception.Message);
    }

    [Fact]
    public void Read_WhenQuantizationWouldMakeAVisitZeroLength_IsRejected()
    {
        SaveValidWorkbook(sheet =>
        {
            sheet.Cell("L2").Value = 30;
            sheet.Cell("M2").Value = 2;
        });

        var exception = Assert.Throws<InvalidDataException>(() =>
            new NursePatientBasicReadingStrategy().Read(_workbookPath));

        Assert.Contains("positive duration for every minimum visit", exception.Message);
        Assert.Contains("cell L2", exception.Message);
    }

    private void SaveValidWorkbook(Action<IXLWorksheet>? modify = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Input");
        sheet.Cell("A2").Value = 1;
        sheet.Cell("B2").Value = "Ada";
        sheet.Cell("C2").Value = 60;
        sheet.Cell("D2").Value = "x";
        sheet.Cell("J2").Value = 1;
        sheet.Cell("K2").Value = "Ben";
        sheet.Cell("L2").Value = 60;
        sheet.Cell("M2").Value = 1;
        modify?.Invoke(sheet);
        workbook.SaveAs(_workbookPath);
    }

    public void Dispose()
    {
        if (File.Exists(_workbookPath))
        {
            File.Delete(_workbookPath);
        }
    }
}
