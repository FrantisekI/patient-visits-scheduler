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
    /// | Name | WeeklyHours | Mon | Tue | Wed | Thu | Fri | Sat | Sun | | Name | TotalMinutes | MinVisits |
    /// 
    /// </summary>
    /// <param name="filePath">Path to the Excel file.</param>
    /// <param name="options"></param>
    /// <returns>A tuple containing lists of nurse requirements and patient requirements.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the Excel file at filePath does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when the workbook structure or cell content cannot be parsed.</exception>
    public ScheduleInput Read(string filePath, ReaderOptions? options = null)
    {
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
            
            // Read Nurses table (e.g. Columns A - I: Name, Hours, Mon..Sun)
            int nurseRow = 2; // skip header
            const int weekDaysColStart = 3;
            while (!worksheet.Cell(nurseRow, 1).IsEmpty())
            {
                string name = worksheet.Cell(nurseRow, 1).GetString();
                int weeklyMinutes = worksheet.Cell(nurseRow, 2).GetValue<int>();
                Time weeklyTime = Time.FromMinutes(weeklyMinutes);

                bool[] availableDays = new bool[AppData.DaysPerWeek];
                for (int d = 0; d < AppData.DaysPerWeek; d++)
                {
                    // Columns C..I correspond to Mon..Sun
                    var cellValue = worksheet.Cell(nurseRow, weekDaysColStart + d).GetString().Trim();
                    availableDays[d] = IsCellTruthy(cellValue);
                }

                nurses.Add(new NurseRequirements(name, weeklyTime, availableDays));
                nurseRow++;
            }

            // Read Patients table (e.g. Columns K - M: Name, TotalHours, MinVisits)
            int patientRow = 2; // skip header
            const int patientColStart = weekDaysColStart + AppData.DaysPerWeek + 1;
            while (!worksheet.Cell(patientRow, patientColStart).IsEmpty())
            {
                string name = worksheet.Cell(patientRow, patientColStart).GetString();
                int requiredMinutes =  worksheet.Cell(patientRow, patientColStart + 1).GetValue<int>();
                Time patientTime = Time.FromMinutes(requiredMinutes);
                
                int minVisits = worksheet.Cell(patientRow, patientColStart + 2).GetValue<int>();
                
                patients.Add(new PatientRequirements(name,  patientTime, minVisits));

                patientRow++;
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

    private static bool IsCellTruthy(string value)
    {
        return value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("x", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("ano", StringComparison.OrdinalIgnoreCase);
    }

    public string[] SupportedExtensions => [".xlsx"];
    public string Key => "basic-read";
    public string DisplayName =>  "Nurse Patient Basic Reading";
    
}
