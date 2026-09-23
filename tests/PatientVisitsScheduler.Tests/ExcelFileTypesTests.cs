using PatientVisitsScheduler.Excel;

namespace PatientVisitsScheduler.Tests;

public class ExcelFileTypesTests
{
    [Fact]
    public void SupportedExtensions_ContainsOnlyXlsx()
    {
        Assert.Equal([".xlsx"], ExcelFileTypes.SupportedExtensions);
    }

    [Theory]
    [InlineData("weekly-requirements.xlsx")]
    [InlineData("WEEKLY-REQUIREMENTS.XLSX")]
    [InlineData("/some/folder/weekly-requirements.XlSx")]
    public void IsSupported_XlsxExtensionWithAnyCasing_ReturnsTrue(string filePath)
    {
        Assert.True(ExcelFileTypes.IsSupported(filePath));
    }

    [Theory]
    [InlineData("weekly-requirements.xls")]
    [InlineData("weekly-requirements.csv")]
    [InlineData("weekly-requirements.xlsx.tmp")]
    [InlineData("weekly-requirements")]
    [InlineData("")]
    [InlineData("/some/folder.xlsx/weekly-requirements")]
    public void IsSupported_UnsupportedOrMissingExtension_ReturnsFalse(string filePath)
    {
        Assert.False(ExcelFileTypes.IsSupported(filePath));
    }
}
