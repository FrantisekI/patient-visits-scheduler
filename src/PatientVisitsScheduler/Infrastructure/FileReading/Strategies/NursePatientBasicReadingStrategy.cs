using ClosedXML.Excel;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.FileReading.Strategies;

public class NursePatientBasicReadingStrategy : IScheduleInputLoaderStrategy
{
    /// <summary>
    /// Reads nurse and patient data from an Excel file.
    /// If sheetName is null or not found, defaults to the last worksheet.
    /// 
    /// Table structure:
    /// 
    /// | A | B | C | D | E | F | G | H | I | J | K | L | M |
    /// | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    /// | Id | Name | WeeklyMinutes | Mon | Tue | Wed | Thu | Fri | | Id | Name | TotalMinutes | MinVisits |
    /// 
    /// </summary>
    /// <param name="filePath">Path to the Excel file.</param>
    /// <param name="options"></param>
    /// <returns>A tuple containing lists of nurse requirements and patient requirements.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the Excel file at filePath does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when the workbook structure or cell content cannot be parsed.</exception>
    public ScheduleInput Read(string filePath, ReaderOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (options == null)
        {
            options = new ReaderOptions();
        }

        string? sheetName = options.SheetName;
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Excel file not found: '{filePath}'", filePath);
        }
        var extension = Path.GetExtension(filePath); 

        if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Unsupported workbook extension for '{filePath}'. " +
                $"Supported extensions: {string.Join(", ", SupportedExtensions)}.");
        }

        try
        {
            var nurses = new List<NurseRequirements>();
            var patients = new List<PatientRequirements>();

            using var workbook = new XLWorkbook(filePath);

            if (!workbook.Worksheets.Any())
            {
                throw new InvalidDataException($"The Excel workbook '{filePath}' contains no worksheets.");
            }

            // Select the requested sheet, or use the last worksheet by default.
            IXLWorksheet worksheet;
            if (sheetName is not null)
            {
                if (!workbook.Worksheets.Contains(sheetName))
                {
                    throw new InvalidDataException($"Worksheet '{sheetName}' was not found in '{filePath}'.");
                }

                worksheet = workbook.Worksheet(sheetName);
            }
            else
            {
                worksheet = workbook.Worksheets.Last();
            }
            
            // Read Nurses table (columns A-H: id, name, minutes, Mon-Fri).
            int nurseRow = 2; // skip header
            const int nurseIdCol = 1;
            const int nurseNameCol = 2;
            const int nurseWeeklyMinutesCol = 3;
            const int weekDaysColStart = 4;
            var nurseIds = new HashSet<int>();
            while (!worksheet.Cell(nurseRow, 1).IsEmpty())
            {
                int id = ReadNonNegativeId(worksheet.Cell(nurseRow, nurseIdCol), "Nurse ID");
                EnsureUniqueId(nurseIds, id, worksheet.Cell(nurseRow, nurseIdCol), "nurse");
                string name = ReadRequiredText(worksheet.Cell(nurseRow, nurseNameCol), "Nurse name");
                int weeklyMinutes = ReadPositiveInt(worksheet.Cell(nurseRow, nurseWeeklyMinutesCol), "Weekly minutes");
                Time weeklyTime = Time.FromMinutes(weeklyMinutes);

                bool[] availableDays = new bool[AppData.WorkDaysPerWeek];
                for (int d = 0; d < AppData.WorkDaysPerWeek; d++)
                {
                    // Columns C..G correspond to Monday-Friday.
                    var dayCell = worksheet.Cell(nurseRow, weekDaysColStart + d);
                    availableDays[d] = ReadDayAvailability(dayCell);
                }

                nurses.Add(new NurseRequirements(name, weeklyTime, availableDays, id));
                nurseRow++;
            }

            EnsureNoPartialRows(worksheet, nurseRow, nurseIdCol, weekDaysColStart + AppData.WorkDaysPerWeek - 1, "nurse");

            // Read Patients table (columns J-M: id, name, total minutes, minimum visits).
            int patientRow = 2; // skip header
            const int patientIdCol = weekDaysColStart + AppData.WorkDaysPerWeek + 1;
            const int patientNameCol = patientIdCol + 1;
            const int patientTotalMinutesCol = patientIdCol + 2;
            const int patientMinVisitsCol = patientIdCol + 3;
            var patientIds = new HashSet<int>();
            while (!worksheet.Cell(patientRow, patientIdCol).IsEmpty())
            {
                int id = ReadNonNegativeId(worksheet.Cell(patientRow, patientIdCol), "Patient ID");
                EnsureUniqueId(patientIds, id, worksheet.Cell(patientRow, patientIdCol), "patient");
                string name = ReadRequiredText(worksheet.Cell(patientRow, patientNameCol), "Patient name");
                int requiredMinutes = ReadPositiveInt(worksheet.Cell(patientRow, patientTotalMinutesCol), "Total minutes");
                Time patientTime = Time.FromMinutes(requiredMinutes);
                int minVisits = ReadPositiveInt(worksheet.Cell(patientRow, patientMinVisitsCol), "Minimum visits");

                if (patientTime / minVisits <= Time.FromMinutes(0))
                {
                    throw InvalidCell(worksheet.Cell(patientRow, patientTotalMinutesCol),
                        $"Total minutes must allow a positive duration for every minimum visit. \nVisit time: {patientTime.TotalMinutes}m,\nMinVisits: {minVisits}.\nWhen rounding to slots of size {Time.FromSlot(1).TotalMinutes}m, \neach visit will take {patientTime / minVisits}m. That is {patientTime / minVisits}m per visit.");
                }

                patients.Add(new PatientRequirements(name, patientTime, minVisits, id));

                patientRow++;
            }
            EnsureNoPartialRows(worksheet, patientRow, patientIdCol, patientMinVisitsCol, "patient");

            if (nurses.Count == 0)
            {
                throw new InvalidDataException($"Worksheet '{worksheet.Name}' must contain at least one nurse row.");
            }

            if (patients.Count == 0)
            {
                throw new InvalidDataException($"Worksheet '{worksheet.Name}' must contain at least one patient row.");
            }
            var scheduleInput = new ScheduleInput {
                Nurses = nurses,
                Patients = patients
            };
            
            return scheduleInput;
        }
        catch (Exception ex) when (ex is not (FileNotFoundException or IOException or InvalidDataException))
        {
            throw new InvalidDataException($"Invalid data structure in Excel file '{filePath}'.", ex);
        }
    }

    private static int ReadNonNegativeId(IXLCell cell, string fieldName)
    {
        if (!cell.TryGetValue<int>(out int value) || value < 0)
        {
            throw InvalidCell(cell, $"{fieldName} must be a non-negative whole number.");
        }

        return value;
    }

    private static int ReadPositiveInt(IXLCell cell, string fieldName)
    {
        if (!cell.TryGetValue<int>(out int value) || value <= 0)
        {
            throw InvalidCell(cell, $"{fieldName} must be a positive whole number.");
        }

        return value;
    }

    private static string ReadRequiredText(IXLCell cell, string fieldName)
    {
        string value = cell.GetString().Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw InvalidCell(cell, $"{fieldName} is required.");
        }

        return value;
    }

    private static bool ReadDayAvailability(IXLCell cell)
    {
        string value = cell.GetString().Trim();
        if (string.IsNullOrEmpty(value) ||
            value.Equals("0", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("false", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("no", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("ne", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("x", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("ano", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        throw InvalidCell(cell, "Availability must be blank, 0/1, true/false, yes/no, or ano/ne.");
    }

    private static void EnsureUniqueId(HashSet<int> ids, int id, IXLCell cell, string entityName)
    {
        if (!ids.Add(id))
        {
            throw InvalidCell(cell, $"Duplicate {entityName} ID '{id}'.");
        }
    }

    private static void EnsureNoPartialRows(IXLWorksheet worksheet, int firstRow, int firstColumn, int lastColumn, string entityName)
    {
        int lastUsedRow = worksheet.LastRowUsed()?.RowNumber() ?? firstRow - 1;
        for (int row = firstRow; row <= lastUsedRow; row++)
        {
            if (Enumerable.Range(firstColumn, lastColumn - firstColumn + 1)
                .Any(column => !worksheet.Cell(row, column).IsEmpty()))
            {
                throw InvalidCell(worksheet.Cell(row, firstColumn),
                    $"{entityName} ID is required when the row contains data.");
            }
        }
    }

    private static InvalidDataException InvalidCell(IXLCell cell, string message) =>
        new($"Invalid value in worksheet '{cell.Worksheet.Name}', cell {cell.Address}: {message}");

    public string[] SupportedExtensions => [".xlsx"];
    public string Key => "basic-read";
    public string DisplayName =>  "Nurse Patient Basic Reading";
    
}
