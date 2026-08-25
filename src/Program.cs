using System.Diagnostics.CodeAnalysis;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.OrToolsTutorial;

namespace PatientVisitsScheduler;

[ExcludeFromCodeCoverage]
class Program
{
    static void Main(string[] args)
    {
        var nurses = new List<NurseRequirements>();
        for (int i = 1; i <= 10; i++)
        {
            nurses.Add(new NurseRequirements($"Nurse #{i}", Time.FromHours(40)));
        }

        var patients = new List<PatientRequirements>
        {
            // Frequent / heavy care patients (5 visits/week)
            new PatientRequirements("Patient 1 (Daily Care)", Time.FromHours(10), 5), // 2h per visit
            new PatientRequirements("Patient 2 (Daily Care)", Time.FromHours(7.5), 5), // 1.5h per visit
            new PatientRequirements("Patient 3 (Daily Care)", Time.FromHours(5), 5),   // 1h per visit
            new PatientRequirements("Patient 4 (Daily Care)", Time.FromHours(5), 5),   // 1h per visit
            new PatientRequirements("Patient 5 (Daily Care)", Time.FromHours(2.5), 5), // 0.5h per visit

            // Moderate care patients (3 visits/week)
            new PatientRequirements("Patient 6 (Dialysis)", Time.FromHours(6), 3),     // 2h per visit
            new PatientRequirements("Patient 7 (Physio)", Time.FromHours(4.5), 3),   // 1.5h per visit
            new PatientRequirements("Patient 8 (Wound Care)", Time.FromHours(3), 3),   // 1h per visit
            new PatientRequirements("Patient 9 (Wound Care)", Time.FromHours(3), 3),   // 1h per visit
            new PatientRequirements("Patient 10 (Meds)", Time.FromHours(1.5), 3),     // 0.5h per visit
            new PatientRequirements("Patient 11 (Meds)", Time.FromHours(1.5), 3),     // 0.5h per visit
            new PatientRequirements("Patient 12 (Meds)", Time.FromHours(1.5), 3),     // 0.5h per visit

            // Light care patients (2 visits/week)
            new PatientRequirements("Patient 13 (Checkup)", Time.FromHours(3), 2),   // 1.5h per visit
            new PatientRequirements("Patient 14 (Checkup)", Time.FromHours(2), 2),   // 1h per visit
            new PatientRequirements("Patient 15 (Checkup)", Time.FromHours(2), 2),   // 1h per visit
            new PatientRequirements("Patient 16 (Checkup)", Time.FromHours(1), 2),   // 0.5h per visit
            new PatientRequirements("Patient 17 (Checkup)", Time.FromHours(1), 2),   // 0.5h per visit

            // Weekly check-ins (1 visit/week)
            new PatientRequirements("Patient 18 (Weekly)", Time.FromHours(2), 1),   // 2h per visit
            new PatientRequirements("Patient 19 (Weekly)", Time.FromHours(1), 1),   // 1h per visit
            new PatientRequirements("Patient 20 (Weekly)", Time.FromHours(1), 1),   // 1h per visit
            new PatientRequirements("Patient 21 (Weekly)", Time.FromHours(0.5), 1), // 0.5h per visit
            new PatientRequirements("Patient 22 (Weekly)", Time.FromHours(0.5), 1), // 0.5h per visit
        };

        Console.WriteLine($"Running solver with {nurses.Count} nurses and {patients.Count} patients...");
        var watch = System.Diagnostics.Stopwatch.StartNew();

        var runner = new SatRunner(nurses, patients);
        runner.Run();

        watch.Stop();
        Console.WriteLine($"\nSolver completed in {watch.ElapsedMilliseconds} ms.");
    }
}