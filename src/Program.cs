using System.Diagnostics.CodeAnalysis;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.OrToolsTutorial;
using PatientVisitsScheduler.Sat;

namespace PatientVisitsScheduler;

[ExcludeFromCodeCoverage]
class Program
{
    static void Main(string[] args)
    {
        string? excelPath = null; //Console.ReadLine();
        if (excelPath is null || excelPath == "")
        {
            Console.WriteLine("Please enter a valid excel path.");
            excelPath = "/home/zapotocf/Downloads/nurses_table.xlsx";
        }
        
        var (nurseRequirementsList, patientRequirementsList) = ExcelReader.ReadFile(excelPath);
        
        foreach (var nurse in nurseRequirementsList)
        {
            Console.WriteLine(nurse);
            foreach (var day in nurse.AvailableDays)
            {
                Console.WriteLine(day);
                
            }
        }
        
        foreach (var patient in patientRequirementsList)
        {
            Console.WriteLine(patient);
        }
        
        var satRunner = new SatRunner(nurseRequirementsList, patientRequirementsList);

        Console.WriteLine(satRunner.Run());
    }
}