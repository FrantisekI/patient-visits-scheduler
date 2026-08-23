namespace PatientVisitsScheduler;
using Google.OrTools.Sat;

using static PatientVisitsScheduler.AppData;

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
            foreach (var ((day, nurseId, patientId), boolVar) in isAssigned)
            {
                if (solver.BooleanValue(boolVar))
                {
                    int startSlot = (int)solver.Value(patientStarts[(day, patientId)]);
                    Time startTime = Time.FromSlot(startSlot);
                    Console.WriteLine($"Day {day}: Nurse {nurseId} visits Patient {patientId} at {startTime}");
                }
            }
        }

        return status;
    }

    private (Dictionary<(int Day, int NurseId), List<IntervalVar>> Intervals, 
        Dictionary<(int Day, int PatientId), IntVar> Starts) 
        CreateNurseIntervalsVars(CpModel model, Dictionary<(int Day, int NurseId, int PatientId), BoolVar> isAssigned)
    {
        var nurseDailyIntervals = new Dictionary<(int Day, int NurseId), List<IntervalVar>>();
        var patientStarts = new Dictionary<(int Day, int PatientId), IntVar>();
        for (int day = 0; day < WorkDaysPerWeek; day++)
        {
            // Initialize collections for the day:
            foreach (var nurse in NurseRequirements)
            {
                nurseDailyIntervals[(day, nurse.Id)] = [];
            }
            
            foreach (var patient in PatientRequirements)
            {
                Time duration = patient.GetOneVisitDuration();
                int durationSlots = duration.ToSlot();

                // Bounds in slot units
                int minStartSlot = AppData.MinWorkDayStart.ToSlot();
                int maxEndSlot   = AppData.MaxWorkDayEnd.ToSlot();
                int maxStartSlot = maxEndSlot - durationSlots;
                int minEndSlot   = minStartSlot + durationSlots;

                var patientStart = model.NewIntVar(minStartSlot, maxStartSlot, $"start_d{day}_p{patient.Id}");
                var patientEnd   = model.NewIntVar(minEndSlot, maxEndSlot, $"end_d{day}_p{patient.Id}");
                
                patientStarts[(day, patient.Id)] = patientStart;
                
                foreach (var nurse in NurseRequirements)
                {
                    var key = (day, nurse.Id, patient.Id);
                    
                    var interval = model.NewOptionalIntervalVar(
                        patientStart, 
                        durationSlots, 
                        patientEnd, 
                        isAssigned[key], 
                        $"interval_d{day}_n{nurse.Id}_p{patient.Id}"
                    );
                    nurseDailyIntervals[(day, nurse.Id)].Add(interval);
                    
                }
            }

            foreach (var nurse in NurseRequirements)
            {
                model.AddNoOverlap(nurseDailyIntervals[(day, nurse.Id)]);
            }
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

public readonly record struct NurseRequirements
{
    private static int _nextId = 0;
    
    public readonly String NurseName;
    public readonly Time WorkTimePerWeek;
    public int Id { get; }

    public NurseRequirements(string nurseName, Time workTimePerWeek)
    {
        NurseName = nurseName;
        WorkTimePerWeek = workTimePerWeek;
        Id = _nextId++;
    }
}

public readonly record struct PatientRequirements
{
    private static int _nextId = 0;
    
    public readonly String PatientName;
    public readonly Time WorkTimePerWeek;
    public readonly int MinVisitsCount;
    public int Id { get;}

    public PatientRequirements(string patientName, Time workTimePerWeek, int minVisitsCount)
    {
        PatientName = patientName;
        WorkTimePerWeek = workTimePerWeek;
        MinVisitsCount = minVisitsCount;
        Id =  _nextId++;        
    }

    public Time GetRequiredVisitDuration()
    {
        return GetOneVisitDuration() * MinVisitsCount;
    }

    /**
     * TODO: currently we return every time the same duration, which doesn't satisfy the total required length.
     * We should later return for some shifts longer and for some shorter duration to make up the time in total. 
     */
    public Time GetOneVisitDuration()
    {
        return WorkTimePerWeek / MinVisitsCount;
    }
}