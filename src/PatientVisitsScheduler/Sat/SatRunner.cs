using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;
using System.Threading;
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

    /// <summary>
    /// Calculates a schedule and stops the CP-SAT search if cancellation is requested.
    /// </summary>
    /// <param name="cancellationToken">A token that can stop an in-progress search.</param>
    public ScheduleResult Run(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        CpModel model = new CpModel();

        // Which nurse visits which patient:
        var isAssigned = CreateBoolVisitedVariables(model);

        // When nurse visits a patient:
        var (nurseDailyIntervals, patientStarts) = CreateNurseIntervalsVars(model, isAssigned);

        cancellationToken.ThrowIfCancellationRequested();

        CpSolver solver = new();
        var callback = new CancellableSolutionCallback(cancellationToken);

        // StopSearch is safe to request from the UI thread through this registration.
        // The callback is also used by CP-SAT while it is searching for solutions.
        using var cancellationRegistration = cancellationToken.Register(callback.StopSearch);
        CpSolverStatus status = solver.Solve(model, callback);

        cancellationToken.ThrowIfCancellationRequested();

        if (status is not (CpSolverStatus.Optimal or CpSolverStatus.Feasible))
        {
            // TODO: Add user-facing ScheduleIssue values here. Give each explainable
            // constraint an assumption literal, then map the solver's infeasibility
            // core back to messages and pass them as ScheduleResult.Issues.
            return new ScheduleResult(false, [], []);
        }

        var nurseLookup = NurseRequirements.ToDictionary(n => n.Id);
        var patientLookup = PatientRequirements.ToDictionary(p => p.Id);

        var visits = new List<ScheduledVisit>();

        foreach (var ((day, nurseId, patientId), boolVar) in isAssigned)
        {
            if (solver.BooleanValue(boolVar))
            {
                int startSlot = (int)solver.Value(patientStarts[(day, patientId)]);
                int durationSlots = (int)solver.Value(nurseDailyIntervals[(day, nurseId, patientId)].SizeExpr());

                var visit = new ScheduledVisit(
                    day,
                    nurseLookup[nurseId],
                    patientLookup[patientId],
                    Time.FromSlot(startSlot),
                    Time.FromSlot(durationSlots)
                );

                visits.Add(visit);
            }
        }

        return new ScheduleResult(true, visits, []);
    }

    private sealed class CancellableSolutionCallback(CancellationToken cancellationToken)
        : CpSolverSolutionCallback
    {
        public override void OnSolutionCallback()
        {
            if (cancellationToken.IsCancellationRequested)
            {
                StopSearch();
            }
        }
    }

    private (Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar> Intervals, 
        Dictionary<(int Day, PatientId PatientId), IntVar> Starts) 
        CreateNurseIntervalsVars(CpModel model, Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> isAssigned)
    {
        var nurseDailyIntervals = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar>();
        var patientStarts = new Dictionary<(int Day, PatientId PatientId), IntVar>();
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
                

                for (int i = 0; i < PatientRequirements.Count; i++)
                {
                    for (int j = i + 1; j < PatientRequirements.Count; j++)
                    {
                        var patientA = PatientRequirements[i];
                        var patientB = PatientRequirements[j];

                        var keyA = (day, nurse.Id, patientA.Id);
                        var keyB = (day, nurse.Id, patientB.Id);

                        // 1. Declare the direction variable
                        var isABeforeB = model.NewBoolVar($"order_d{day}_n{nurse.Id}_p{patientA.Id}_before_p{patientB.Id}");

                        int transitSlots = MovingTimeDuration.ToSlot();

                        // 2. Tie the order directly to the spacing constraint
                        // If (isAssigned[A] AND isAssigned[B] AND isABeforeB) => start(B) >= end(A) + transit
                        model.Add(nurseDailyIntervals[keyB].StartExpr() >= 
                                  nurseDailyIntervals[keyA].EndExpr() + transitSlots)
                            .OnlyEnforceIf(new[] { isAssigned[keyA], isAssigned[keyB], isABeforeB });

                        // If (isAssigned[A] AND isAssigned[B] AND NOT isABeforeB) => start(A) >= end(B) + transit
                        model.Add(nurseDailyIntervals[keyA].StartExpr() >= 
                                  nurseDailyIntervals[keyB].EndExpr() + transitSlots)
                            .OnlyEnforceIf(new[] { isAssigned[keyA], isAssigned[keyB], isABeforeB.Not() });
                    }
                }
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

    private Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> CreateBoolVisitedVariables(CpModel model)
    {
        var isAssigned = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar>();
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
