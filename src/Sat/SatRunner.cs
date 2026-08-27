using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;
using static PatientVisitsScheduler.AppData;

namespace PatientVisitsScheduler.Sat;

public class SatRunner
{
    public readonly List<NurseRequirements> NurseRequirements;
    public readonly List<PatientRequirements> PatientRequirements;

    public SatRunner(List<NurseRequirements> nurseRequirements, List<PatientRequirements> patientRequirements)
    {
        NurseRequirements = nurseRequirements;
        PatientRequirements = patientRequirements;
    }

    public CpSolverStatus Run()
    {
        CpModel model = new CpModel();

        // Which nurse visits which patient:
        var isAssigned = CreateBoolVisitedVariables(model);

        // When nurse visits a patient:

        var (nurseDailyIntervals, patientStarts) = CreateNurseIntervalsVars(model, isAssigned);
        
        
        CpSolver solver = new();
        CpSolverStatus status = solver.Solve(model);

        if (status is CpSolverStatus.Optimal or CpSolverStatus.Feasible)
{
    // 1. Filter and extract the solved values
    var activeAssignments = isAssigned
        .Where(kvp => solver.BooleanValue(kvp.Value))
        .Select(kvp => 
        {
            var (day, nurseId, patientId) = kvp.Key;
            long startSlot = solver.Value(patientStarts[(day, patientId)]);
            long duration = solver.Value(nurseDailyIntervals[(day, nurseId, patientId)].SizeExpr());
    
            return (day, nurseId, patientId, startSlot, duration);
        });

    // 2. Group by Nurse
    var groupedByNurse = activeAssignments
        .GroupBy(a => a.nurseId)
        .OrderBy(g => g.Key);

    // 3. Print the results per nurse
    foreach (var nurseGroup in groupedByNurse)
    {
        Console.WriteLine($"\n=== Schedule for Nurse {nurseGroup.Key} ===");
        
        long totalNurseSlots = 0; // Tracks the total over all days

        // 4. Group the current nurse's assignments by Day
        var groupedByDay = nurseGroup
            .GroupBy(a => a.day)
            .OrderBy(g => g.Key);

        foreach (var dayGroup in groupedByDay)
        {
            long dailySlots = 0; // Tracks the total for just this day
            Console.WriteLine($"  [Day {dayGroup.Key}]");

            // Sort visits chronologically within this day
            var sortedVisits = dayGroup.OrderBy(a => a.startSlot);

            foreach (var a in sortedVisits)
            {
                var startTime = Time.FromSlot((int)a.startSlot);
                var durationTime = Time.FromSlot((int)a.duration);

                Console.WriteLine($"    - Visits Patient {a.patientId} at {startTime} for {durationTime} hours");
                
                dailySlots += a.duration;
                totalNurseSlots += a.duration;
            }

            // Print the daily total at the end of the day group
            var dailyTotalTime = Time.FromSlot((int)dailySlots);
            Console.WriteLine($"  => Total for Day {dayGroup.Key}: {dailyTotalTime} hours\n");
        }

        // 5. Print the grand total for this nurse across all days
        var totalWorkedTime = Time.FromSlot((int)totalNurseSlots);
        Console.WriteLine($"--- Total time worked overall: {totalWorkedTime} hours ---");
    }
}
        
        return status;
    }

    private (Dictionary<(int Day, int NurseId, int PatientId), IntervalVar> Intervals, 
        Dictionary<(int Day, int PatientId), IntVar> Starts) 
        CreateNurseIntervalsVars(CpModel model, Dictionary<(int Day, int NurseId, int PatientId), BoolVar> isAssigned)
    {
        var nurseDailyIntervals = new Dictionary<(int Day, int NurseId, int PatientId), IntervalVar>();
        var patientStarts = new Dictionary<(int Day, int PatientId), IntVar>();
        for (int day = 0; day < WorkDaysPerWeek; day++)
        {
            foreach (var patient in PatientRequirements)
            {
                Time duration = patient.GetOneVisitDuration();
                int durationSlots = duration.ToSlot();

                // Bounds in slot units
                int minStartSlot = AppData.MinWorkDayStart.ToSlot();
                int maxEndSlot   = AppData.MaxWorkDayEnd.ToSlot();
                var patientStart = model.NewIntVar(minStartSlot, maxEndSlot, $"start_d{day}_p{patient.Id}");
                var patientEnd   = model.NewIntVar(minStartSlot, maxEndSlot, $"end_d{day}_p{patient.Id}");

                patientStarts[(day, patient.Id)] = patientStart;
                
                foreach (var nurse in NurseRequirements)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var isAssignedVar = isAssigned[key];
                    var durationVar = model.NewIntVar(0, NormalWorkingTimePerDay.ToSlot(), $"dur_d{day}_n{nurse.Id}_p{patient.Id}");
                    
                    model.Add(durationVar >= patient.GetOneVisitDuration().ToSlot()).OnlyEnforceIf(isAssignedVar);
                    
                    model.Add(durationVar == 0).OnlyEnforceIf(isAssignedVar.Not());
                    
                    var interval = model.NewOptionalIntervalVar(
                        patientStart, 
                        durationVar, 
                        patientEnd, 
                        isAssignedVar, 
                        $"interval_d{day}_n{nurse.Id}_p{patient.Id}"
                    );
                    nurseDailyIntervals[key] = interval;
                    
                }
            }

            
            foreach (var nurse in NurseRequirements)
            {
                List<IntervalVar> allPatientInterval = [];
                List<LinearExpr> activeDurationsPerDay = [];
                foreach (var patient in PatientRequirements)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var interval = nurseDailyIntervals[key];
                    
                    allPatientInterval.Add(interval);
                    activeDurationsPerDay.Add(interval.SizeExpr());
                }
                model.AddNoOverlap(allPatientInterval);
                model.Add(LinearExpr.Sum(activeDurationsPerDay) <= NormalWorkingTimePerDay.ToSlot());
            }
        }

        
        foreach (var nurse in NurseRequirements)
        {
            List<LinearExpr> activeDurationsWeek = [];
            for (int day = 0; day < WorkDaysPerWeek; day++)
            {
                foreach (var patient in PatientRequirements)       
                {
                    var interval = nurseDailyIntervals[(day, nurse.Id, patient.Id)];
                    
                    activeDurationsWeek.Add(interval.SizeExpr());
                }
            }

            model.Add(LinearExpr.Sum(activeDurationsWeek) <= nurse.WorkTimePerWeek.ToSlot());
        }
        
        return (nurseDailyIntervals, patientStarts);
    }

    private Dictionary<(int Day, int NurseId, int PatientId), BoolVar> CreateBoolVisitedVariables(CpModel model)
    {
        var isAssigned = new Dictionary<(int Day, int NurseId, int PatientId), BoolVar>();
        foreach (var patient in PatientRequirements)
        {
            var weeklyVisitVars = new List<BoolVar>();
            for (int day = 0; day < WorkDaysPerWeek; day++)
            {
                var dailyNursesForPatient = new List<BoolVar>();
                foreach (var nurse in NurseRequirements)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var isNurseAssigned = model.NewBoolVar($"assign_d{day}_n{nurse.Id}_p{patient.Id}");
                    
                    isAssigned[key] = isNurseAssigned;
                    
                    dailyNursesForPatient.Add(isNurseAssigned);
                }
        
                model.AddAtMostOne(dailyNursesForPatient);
                weeklyVisitVars.AddRange(dailyNursesForPatient);
            }
            model.Add(LinearExpr.Sum(weeklyVisitVars) >= patient.MinVisitsCount);
        }

        return isAssigned;
    }
}