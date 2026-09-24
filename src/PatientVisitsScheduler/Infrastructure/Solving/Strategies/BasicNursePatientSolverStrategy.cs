using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;
using System.Globalization;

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
    /// <param name="maximumExecutionTime">How long is the max duration for the solving</param>
    /// <summary>
    /// Calculates a schedule, stopping when cancelled or when the supplied CP-SAT time limit expires.
    /// </summary>
    public ScheduleResult Solve(
        ScheduleInput input,
        CancellationToken cancellationToken = default,
        TimeSpan? maximumExecutionTime = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();
        ValidateUniqueIds(input);

        CpModel model = new CpModel();
        // Which nurse visits which patient:
        var (isAssigned, patientShortfall) = CreateBoolVisitedVariables(model, input);
        var patientNurseRelationships = CreatePatientNurseRelationshipVariables(model, isAssigned, input);

        // When nurse visits a patient:
        var (nurseDailyIntervals, patientStarts, nurseOvertime, nurseWeeklyOvertime, patientCareShortfall) =
            CreateNurseIntervalsVars(model, isAssigned, input);

        model.Minimize(
            LinearExpr.Sum(patientShortfall.Values) * 1000 +   // missed visits are expensive
            LinearExpr.Sum(patientCareShortfall.Values) * 100 + // missing care time is also expensive
            LinearExpr.Sum(nurseOvertime.Values) * 1   +       // extra minutes are cheap
            LinearExpr.Sum(nurseWeeklyOvertime.Values) * 10 +  // extra weekly minutes are more expensive
            LinearExpr.Sum(patientNurseRelationships.Values) * 1 // each additional nurse reduces continuity of care
        );

        cancellationToken.ThrowIfCancellationRequested();

        CpSolver solver = new();
        var timeLimit = maximumExecutionTime ?? TimeSpan.FromMinutes(2);
        if (timeLimit <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumExecutionTime));
        }

        solver.StringParameters = $"max_time_in_seconds: {timeLimit.TotalSeconds.ToString(CultureInfo.InvariantCulture)}";
        var callback = new CancellableSolutionCallback(cancellationToken);

        // StopSearch is safe to request from the UI thread through this registration.
        // The callback is also used by CP-SAT while it is searching for solutions.
        using var cancellationRegistration = cancellationToken.Register(callback.StopSearch);
        CpSolverStatus status = solver.Solve(model, callback);

        cancellationToken.ThrowIfCancellationRequested();
        
        var nurseLookup = input.Nurses.ToDictionary(n => n.Id);
        var patientLookup = input.Patients.ToDictionary(p => p.Id);
        var visits = new List<ScheduledVisit>();

        if (status is not (CpSolverStatus.Optimal or CpSolverStatus.Feasible))
        {
            // This should not happen
            return new ScheduleResult(false, [], []);
        }

        var issues = new List<ScheduleIssue>();

        // --- Patients who wouldn't get all their required visits ---
        foreach (var (patientId, shortfallVar) in patientShortfall)
        {
            int missed = (int)solver.Value(shortfallVar);
            if (missed > 0)
            {
                var patient = patientLookup[patientId];
                issues.Add(new ScheduleIssue(
                    "Patient", patient.Id,
                    $"{patient.PatientName} would get {missed} fewer visit(s) than required " +
                    $"({patient.MinVisitsCount - missed} of {patient.MinVisitsCount})."));
            }
        }

        // --- Patients who would receive less total care time than required ---
        foreach (var (patientId, careShortfallVar) in patientCareShortfall)
        {
            int slots = (int)solver.Value(careShortfallVar);
            if (slots > 0)
            {
                var patient = patientLookup[patientId];
                issues.Add(new ScheduleIssue(
                    "Patient", patient.Id,
                    $"{patient.PatientName} would receive {Time.FromSlot(slots)} less care time than required this week."));
            }
        }

        // --- Nurses who'd need to work over the daily limit on a specific day ---
        foreach (var (key, overtimeVar) in nurseOvertime)
        {
            var (day, nurseId) = key;
            int slots = (int)solver.Value(overtimeVar);
            if (slots > 0)
            {
                var nurse = nurseLookup[nurseId];
                issues.Add(new ScheduleIssue(
                    "Nurse", nurse.Id,
                    $"{nurse.NurseName} would need to work {Time.FromSlot(slots)} more than the daily limit on day {day + 1}."));
            }
        }

        // --- Nurses who'd need more than their weekly limit, across the whole week ---
        foreach (var (nurseId, weeklyOvertimeVar) in nurseWeeklyOvertime)
        {
            int slots = (int)solver.Value(weeklyOvertimeVar);
            if (slots > 0)
            {
                var nurse = nurseLookup[nurseId];
                issues.Add(new ScheduleIssue(
                    "Nurse", nurse.Id,
                    $"{nurse.NurseName} would need {Time.FromSlot(slots)} more capacity this week, beyond their weekly limit."));
            }
        }
        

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

        return new ScheduleResult(true, visits, issues);
    }

    private static void ValidateUniqueIds(ScheduleInput input)
    {
        var nurseIds = new HashSet<NurseId>();
        foreach (var nurse in input.Nurses)
        {
            if (!nurseIds.Add(nurse.Id))
            {
                throw new ArgumentException(
                    $"Schedule input contains duplicate nurse ID '{nurse.Id}'.",
                    nameof(input));
            }
        }

        var patientIds = new HashSet<PatientId>();
        foreach (var patient in input.Patients)
        {
            if (!patientIds.Add(patient.Id))
            {
                throw new ArgumentException(
                    $"Schedule input contains duplicate patient ID '{patient.Id}'.",
                    nameof(input));
            }
        }
    }

    /// <summary>
    /// Tracks whether a nurse visits a patient at least once during the week. These
    /// variables let the objective prefer a patient's visits to be performed by one
    /// main nurse instead of unnecessarily spreading them across several nurses.
    /// </summary>
    private static Dictionary<(NurseId NurseId, PatientId PatientId), BoolVar>
        CreatePatientNurseRelationshipVariables(
            CpModel model,
            Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> isAssigned,
            ScheduleInput input)
    {
        var relationships = new Dictionary<(NurseId NurseId, PatientId PatientId), BoolVar>();

        foreach (var patient in input.Patients)
        {
            foreach (var nurse in input.Nurses)
            {
                var relationship = model.NewBoolVar($"nurse_{nurse.Id}_visits_patient_{patient.Id}");
                relationships[(nurse.Id, patient.Id)] = relationship;

                var weeklyAssignments = new List<LinearExpr>();
                for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
                {
                    var assignment = isAssigned[(day, nurse.Id, patient.Id)];
                    weeklyAssignments.Add(assignment);
                    model.AddImplication(assignment, relationship);
                }

                // A relationship is true only if the nurse actually has at least one visit.
                model.Add(LinearExpr.Sum(weeklyAssignments) >= relationship);
            }
        }

        return relationships;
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
    /// <param name="model">
    ///     The CP-SAT model to which the variables and constraints will be added.
    /// </param>
    /// <param name="isAssigned">Dictionary of bool variables telling the optional intervals if for triple - nurse, patient, day this interval should exist</param>
    /// <param name="input">
    ///     The scheduling input containing the list of nurses and patients.
    /// </param>
    /// <returns>A dictionary mapping (day, nurseId, patientId) tuples to the corresponding boolean variables.</returns>
    private (Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar> Intervals,
        Dictionary<(int Day, PatientId PatientId), IntVar> Starts,
        Dictionary<(int Day, NurseId NurseId), IntVar> NurseOvertime,
        Dictionary<NurseId, IntVar> NurseWeeklyOvertime,
        Dictionary<PatientId, IntVar> PatientCareShortfall)
        CreateNurseIntervalsVars(CpModel model, Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> isAssigned, ScheduleInput input)
    {
        var nurseDailyIntervals = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), IntervalVar>();
        var patientStarts = new Dictionary<(int Day, PatientId PatientId), IntVar>();

        // Create interval variables for each nurse-patient assignment on this 
        Dictionary<(int Day, NurseId NurseId), IntVar> nurseOvertime = new();
        Dictionary<NurseId, IntVar> nurseWeeklyOvertime = new();
        Dictionary<PatientId, IntVar> patientCareShortfall = new();
        for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
        {
            foreach (var patient in input.Patients)
            {
                // Bounds in slot units
                int minStartSlot = AppData.MinWorkDayStart.ToSlot();
                int maxEndSlot = AppData.MaxWorkDayEnd.ToSlot();
                var patientStart = model.NewIntVar(minStartSlot, maxEndSlot, $"start_d{day}_p{patient.Id}");
                var patientEnd = model.NewIntVar(minStartSlot, maxEndSlot, $"end_d{day}_p{patient.Id}");

                patientStarts[(day, patient.Id)] = patientStart;

                foreach (var nurse in input.Nurses)
                {
                    var key = (day, nurse.Id, patient.Id);
                    var isAssignedVar = isAssigned[key];
                    var durationVar = model.NewIntVar(0, AppData.DayLength.ToSlot(), $"dur_d{day}_n{nurse.Id}_p{patient.Id}");

                    int totalSlots = patient.MinVisitsTimePerWeek.ToSlot();
                    int baseDurationSlots = totalSlots / patient.MinVisitsCount;
                    int longestDurationSlots = baseDurationSlots +
                        (totalSlots % patient.MinVisitsCount == 0 ? 0 : 1);

                    // Every visit takes either the base duration or one additional slot.
                    // The total-duration constraint below decides exactly how many are longer.
                    model.Add(durationVar >= baseDurationSlots).OnlyEnforceIf(isAssignedVar);
                    model.Add(durationVar <= longestDurationSlots).OnlyEnforceIf(isAssignedVar);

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
                            .OnlyEnforceIf(new ILiteral[] { isAssigned[keyA], isAssigned[keyB], isABeforeB });

                        // If (isAssigned[A] AND isAssigned[B] AND NOT isABeforeB) => start(A) >= end(B) + transit
                        model.Add(nurseDailyIntervals[keyA].StartExpr() >=
                                  nurseDailyIntervals[keyB].EndExpr() + transitSlots)
                            .OnlyEnforceIf(new[] { isAssigned[keyA], isAssigned[keyB], isABeforeB.Not() });
                    }
                }
                // model.Add(LinearExpr.Sum(activeDurationsPerDay) <= AppData.NormalWorkingTimePerDay.ToSlot());
                var overtime = model.NewIntVar(0, AppData.DayLength.ToSlot(), $"overtime_d{day}_n{nurse.Id}");
                nurseOvertime[(day, nurse.Id)] = overtime;
                model.Add(LinearExpr.Sum(activeDurationsPerDay) <= AppData.NormalWorkingTimePerDay.ToSlot() + overtime);
            }
        }

        // Deliver the patient's complete weekly care time whenever possible. If the
        // model must return a partial schedule, the shortfall is minimized and can
        // be reported alongside the missed-visit count.
        foreach (var patient in input.Patients)
        {
            var assignedDurationVars = new List<LinearExpr>();
            for (int day = 0; day < AppData.WorkDaysPerWeek; day++)
            {
                foreach (var nurse in input.Nurses)
                {
                    assignedDurationVars.Add(
                        nurseDailyIntervals[(day, nurse.Id, patient.Id)].SizeExpr());
                }
            }

            int totalSlots = patient.MinVisitsTimePerWeek.ToSlot();
            var careShortfall = model.NewIntVar(0, totalSlots, $"care_shortfall_p{patient.Id}");
            patientCareShortfall[patient.Id] = careShortfall;
            model.Add(LinearExpr.Sum(assignedDurationVars) + careShortfall == totalSlots);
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
            var weeklyOvertime = model.NewIntVar(0, AppData.DaysPerWeek * AppData.DayLength.ToSlot(), $"weekly_overtime_n{nurse.Id}");
            nurseWeeklyOvertime[nurse.Id] = weeklyOvertime;
            model.Add(LinearExpr.Sum(activeDurationsWeek) <= nurse.WorkTimePerWeek.ToSlot() + weeklyOvertime);
        }

        return (nurseDailyIntervals, patientStarts, nurseOvertime, nurseWeeklyOvertime, patientCareShortfall);
    }

    private (Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar> IsAssigned, Dictionary<PatientId, IntVar> PatientShortfall) CreateBoolVisitedVariables(CpModel model, ScheduleInput input)
    {
        var isAssigned = new Dictionary<(int Day, NurseId NurseId, PatientId PatientId), BoolVar>();
        var patientShortfall = new Dictionary<PatientId, IntVar>();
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
            patientShortfall[patient.Id] = model.NewIntVar(0, patient.MinVisitsCount, $"shortfall_p{patient.Id}");
            // Equality prevents the solver from assigning more visits than requested.
            model.Add(LinearExpr.Sum(weeklyVisitVars) + patientShortfall[patient.Id] == patient.MinVisitsCount);
        }

        return (isAssigned, patientShortfall);
    }
}
