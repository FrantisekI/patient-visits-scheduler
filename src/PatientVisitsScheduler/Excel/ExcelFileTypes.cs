namespace PatientVisitsScheduler.Excel;

/// <summary>
/// Defines workbook file extensions accepted by the Excel import workflow.
/// </summary>
public static class ExcelFileTypes
{
    /// <summary>
    /// File extensions accepted as input workbooks.
    /// </summary>
    public static IReadOnlyList<string> SupportedExtensions { get; } = [".xlsx"];

    /// <summary>
    /// Determines whether a file path has a supported workbook extension.
    /// </summary>
    /// <param name="filePath">Path whose extension should be checked.</param>
    /// <returns><c>true</c> when the file extension is supported; otherwise <c>false</c>.</returns>
    public static bool IsSupported(string filePath)
    {
        return SupportedExtensions.Contains(
            Path.GetExtension(filePath),
            StringComparer.OrdinalIgnoreCase);
    }
}
