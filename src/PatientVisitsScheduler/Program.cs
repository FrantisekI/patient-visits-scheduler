using System.Diagnostics.CodeAnalysis;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.FileManagement;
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

        var manager = new ScheduleFileManager(excelPath);
        var constraints = manager.ReadInput();
        var (nurseRequirementsList, patientRequirementsList) = (constraints.Nurses, constraints.Patients);


        var satRunner = new SatRunner();

        var scheduleResult = satRunner.Run(new ScheduleInput{ 
            Nurses = nurseRequirementsList, 
            Patients = patientRequirementsList
        });

    Console.WriteLine(scheduleResult);

        manager.ExportSchedule(scheduleResult);
        Console.WriteLine("Press any key to exit.");
    }
}
