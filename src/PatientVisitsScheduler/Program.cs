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
        
        var (nurseRequirementsList, patientRequirementsList) = ExcelReader.ReadFile(excelPath, "Sheet2");
        
        
        var satRunner = new SatRunner(nurseRequirementsList, patientRequirementsList);

        var scheduleResult = satRunner.Run();
        Console.WriteLine(scheduleResult);

        var manager = new ExcelManager(excelPath);
        manager.ExportSchedule(scheduleResult);
    }
}