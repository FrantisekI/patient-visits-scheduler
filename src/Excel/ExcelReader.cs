using ClosedXML.Excel;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Excel;

using static PatientVisitsScheduler.AppData;

public class ExcelReader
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
    /// | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    ///
    /// </summary>
    public static (List<NurseRequirements> Nurses, List<PatientRequirements> Patients) 
        ReadFile(string filePath, string? sheetName = null)
    {
        var nurses = new List<NurseRequirements>();
        var patients = new List<PatientRequirements>();

        using var workbook = new XLWorkbook(filePath);

        // Select the target sheet (or fall back to the last worksheet)
        IXLWorksheet worksheet;
        if (sheetName != null && workbook.Worksheets.Contains(sheetName))
        {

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

            bool[] availableDays = new bool[DaysPerWeek];
            for (int d = 0; d < DaysPerWeek; d++)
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
        const int patientColStart = weekDaysColStart + DaysPerWeek + 1;
        while (!worksheet.Cell(patientRow, patientColStart).IsEmpty())
        {
            string name = worksheet.Cell(patientRow, patientColStart).GetString();
            int requiredMinutes =  worksheet.Cell(patientRow, patientColStart + 1).GetValue<int>();
            Time patientTime = Time.FromMinutes(requiredMinutes);
            
            int minVisits = worksheet.Cell(patientRow, patientColStart + 2).GetValue<int>();
            
            patients.Add(new PatientRequirements(name,  patientTime, minVisits));

            patientRow++;
        }

        return (nurses, patients);
    }

    private static bool IsCellTruthy(string value)
    {
        return value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("x", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("ano", StringComparison.OrdinalIgnoreCase);
    }
}
