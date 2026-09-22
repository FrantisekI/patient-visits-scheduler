using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Solving.Strategies;

public class BasicNursePatientSolverStrategy : ISolverConstraintsStrategy
{
    public string Key => "basic-nurse-patient-solver";
    public string DisplayName => "Basic Nurse Patient Solver";

    /// <summary>
    /// Calculates a schedule and stops the CP-SAT search if cancellation is requested.
    /// </summary>
    /// <param name="input">Constraints we want to satisfy</param>
    /// <param name="cancellationToken">A token that can stop an in-progress search.</param>
    public ScheduleResult Solve(ScheduleInput input, CancellationToken cancellationToken = default)
    {
        
        cancellationToken.ThrowIfCancellationRequested();

        CpModel model = new CpModel();

        // Which nurse visits which patient:
        var isAssigned = CreateBoolVisitedVariables(model, input);

        // When nurse visits a patient:
        var (nurseDailyIntervals, patientStarts) = CreateNurseIntervalsVars(model, isAssigned, input);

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

        var nurseLookup = input.Nurses.ToDictionary(n => n.Id);
        var patientLookup = input.Patients.ToDictionary(p => p.Id);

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

    /// <summary>
    /// Bridges the application's <see cref="CancellationToken"/> to the OR-Tools search.
    /// OR-Tools invokes <see cref="OnSolutionCallback"/> whenever it finds a solution;
    /// if cancellation was requested, the callback tells the solver to stop searching.
    /// </summary>
    /// <remarks>
    /// The callback does not cancel the token or interrupt managed code directly. It only
    /// requests that the currently running CP-SAT search finish as soon as OR-Tools can
    /// safely stop. The token registration in <see cref="Solve"/> also handles cancellation
    /// while the solver has not found another solution yet.
    /// </remarks>
    private sealed class CancellableSolutionCallback(CancellationToken cancellationToken)
        : CpSolverSolutionCallback
    {
        /// <summary>
        /// Checks whether the caller requested cancellation after each solution is found.
        /// </summary>
        public override void OnSolutionCallback()
        {
            if (cancellationToken.IsCancellationRequested)
            {
                StopSearch();
            }
        }
    }

    /// <summary>
    /// Creates the interval variables for each nurse-patient assignment on each day.
    /// The intervals are optional and only exist if the corresponding boolean variable is true.
    /// </summary>
    /// 
    /// <param name="model">The CP-SAT model to which the variables and constraints will be added.</param>
    /// <param name="input">The scheduling input containing the list of nurses and patients.</param>
    /// <returns>A dictionary mapping (day, nurseId, patientId) tuples to the corresponding boolean variables.</returns> <summary>
/// 
/// </summary>
/// <param name="model"></param>
/// <param name="isAssigned"></param>
/// <param name="input"></param>
/// <returns></returns>
    private (Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar> Intervals, 
        Dictionary<(int Day, PatientId PatientId), IntVar> Starts) 
        CreateNurseIntervalsVars(CpModel model, Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> isAssigned, ScheduleInput input)
    {
        var nurseDailyIntervals = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar>();
        var patientStarts = new Dictionary<(int Day, PatientId PatientId), IntVar>();
 
        // Create interval variables for each nurse-patient assignment on this day
        for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
        {
            foreach (var patient in input.Patients)
            {
                Time duration = patient.GetOneVisitDuration();
                int durationSlots = duration.ToSlot();

                // Bounds in slot units
                int minStartSlot = AppData.MinWorkDayStart.ToSlot();
                int maxEndSlot   = AppData.MaxWorkDayEnd.ToSlot();
                var patientStart = model.NewIntVar(minStartSlot, maxEndSlot, $"start_d{day}_p{patient.Id}");
                var patientEnd   = model.NewIntVar(minStartSlot, maxEndSlot, $"end_d{day}_p{patient.Id}");

                patientStarts[(day, patient.Id)] = patientStart;
                
                foreach (var nurse in input.Nurses)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var isAssignedVar = isAssigned[key];
                    var durationVar = model.NewIntVar(0, AppData.NormalWorkingTimePerDay.ToSlot(), $"dur_d{day}_n{nurse.Id}_p{patient.Id}");
                    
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

            
            foreach (var nurse in input.Nurses)
            {
                List<IntervalVar> allPatientInterval = [];
                List<LinearExpr> activeDurationsPerDay = [];
                foreach (var patient in input.Patients)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var interval = nurseDailyIntervals[key];
                    
                    allPatientInterval.Add(interval);
                    activeDurationsPerDay.Add(interval.SizeExpr());
                }
                model.AddNoOverlap(allPatientInterval);
                

                for (PatientId i = 0; i < input.Patients.Count; i++)
                {
                    for (PatientId j = i + 1; j < input.Patients.Count; j++)
                    {
                        var patientA = input.Patients[i];
                        var patientB = input.Patients[j];

                        var keyA = (day, nurse.Id, patientA.Id);
                        var keyB = (day, nurse.Id, patientB.Id);

                        // 1. Declare the direction variable
                        var isABeforeB = model.NewBoolVar($"order_d{day}_n{nurse.Id}_p{patientA.Id}_before_p{patientB.Id}");

                        int transitSlots = AppData.MovingTimeDuration.ToSlot();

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
                model.Add(LinearExpr.Sum(activeDurationsPerDay) <= AppData.NormalWorkingTimePerDay.ToSlot());
            }
        }

        

        // Ensure no nurse exceeds their weekly work time limit       
        foreach (var nurse in input.Nurses)
        {
            List<LinearExpr> activeDurationsWeek = [];
            for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
            {
                foreach (var patient in input.Patients)       
                {
                    var interval = nurseDailyIntervals[(day, nurse.Id, patient.Id)];
                    
                    activeDurationsWeek.Add(interval.SizeExpr());
                }
            }

            model.Add(LinearExpr.Sum(activeDurationsWeek) <= nurse.WorkTimePerWeek.ToSlot());
        }
        
        return (nurseDailyIntervals, patientStarts);
    }

    private Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> CreateBoolVisitedVariables(CpModel model, ScheduleInput input)
    {
        var isAssigned = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar>();
        foreach (var patient in input.Patients)
        {
            var weeklyVisitVars = new List<BoolVar>();
            for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
            {
                var dailyNursesForPatient = new List<BoolVar>();
                foreach (var nurse in input.Nurses)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var isNurseAssigned = model.NewBoolVar($"assign_d{day}_n{nurse.Id}_p{patient.Id}");

                    if (nurse.AvailableDays[day] == false)
                    {
                        model.Add(isNurseAssigned == 0);
                    }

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