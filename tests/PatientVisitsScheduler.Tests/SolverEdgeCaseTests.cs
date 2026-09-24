using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Solving.Strategies;
using PatientVisitsScheduler.Sat;
using System.Reflection;

namespace PatientVisitsScheduler.Tests;

public class SolverEdgeCaseTests
{
    [Fact]
    public void Run_EmptyInput_ReturnsAnEmptyFeasibleSchedule()
    {
        var result = Run([], []);

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Visits);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Run_NursesButNoPatients_ReturnsAnEmptyFeasibleSchedule()
    {
        var result = Run([new NurseRequirements("Ada", Time.FromHours(40))], []);

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Visits);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Run_PatientsButNoNurses_ReportsEveryVisitAsPatientShortfall()
    {
        var patient = new PatientRequirements("Ben", Time.FromHours(2), 2);

        var result = Run([], [patient]);

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Visits);
        Assert.Contains(result.Issues, issue =>
            issue.Subject == "Patient" &&
            issue.Id == patient.Id.Value &&
            issue.Message.Contains("2 fewer visit"));
        Assert.Contains(result.Issues, issue =>
            issue.Subject == "Patient" &&
            issue.Id == patient.Id.Value &&
            issue.Message.Contains("02:00 less care time"));
    }

    [Fact]
    public void Run_PreCancelledToken_ThrowsOperationCanceledException()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            new SatRunner().Run(
                new ScheduleInput { Nurses = [], Patients = [] },
                cancellation.Token));
    }

    [Fact]
    public void CancellableSolutionCallback_WhenCancelled_RequestsTheSolverToStop()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var callbackType = typeof(BasicNursePatientSolverStrategy).GetNestedType(
            "CancellableSolutionCallback",
            BindingFlags.NonPublic);
        Assert.NotNull(callbackType);
        var callback = Assert.IsAssignableFrom<CpSolverSolutionCallback>(Activator.CreateInstance(
            callbackType!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            args: [cancellation.Token],
            culture: null));

        var exception = Record.Exception(callback.OnSolutionCallback);

        Assert.Null(exception);
    }

    [Fact]
    public void Run_VisitThatExactlyFillsTheWorkingWindow_CanEndAtTheLatestAllowedTime()
    {
        var patient = new PatientRequirements("Ben", Time.FromHours(11), 1);

        var result = Run([new NurseRequirements("Ada", Time.FromHours(40))], [patient]);

        var visit = Assert.Single(result.Visits);
        Assert.Equal(AppData.MinWorkDayStart, visit.StartTime);
        Assert.Equal(AppData.MaxWorkDayEnd, visit.EndTime);
    }

    [Fact]
    public void Run_VisitLongerThanTheWorkingWindow_IsNotPlacedOutsideTheWindow()
    {
        var patient = new PatientRequirements("Ben", Time.FromHours(11.5), 1);

        var result = Run([new NurseRequirements("Ada", Time.FromHours(40))], [patient]);

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Visits);
        Assert.Contains(result.Issues, issue =>
            issue.Subject == "Patient" && issue.Id == patient.Id.Value);
    }

    [Fact]
    public void Run_NineHourVisit_ReportsOneHourOfDailyOvertime()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(40));
        var patient = new PatientRequirements("Ben", Time.FromHours(9), 1);

        var result = Run([nurse], [patient]);

        var issue = Assert.Single(result.Issues);
        Assert.Equal("Nurse", issue.Subject);
        Assert.Equal(nurse.Id.Value, issue.Id);
        Assert.Contains("01:00", issue.Message);
        Assert.Contains("daily limit", issue.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Run_WeeklyCapacityExceededByOneHour_ReportsOneHourOfWeeklyOvertime()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(1));
        var patient = new PatientRequirements("Ben", Time.FromHours(2), 1);

        var result = Run([nurse], [patient]);

        var issue = Assert.Single(result.Issues);
        Assert.Equal("Nurse", issue.Subject);
        Assert.Equal(nurse.Id.Value, issue.Id);
        Assert.Contains("01:00", issue.Message);
        Assert.Contains("this week", issue.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Run_MultipleWeeklyVisits_PrefersOneNurseForThePatient()
    {
        List<NurseRequirements> nurses =
        [
            new NurseRequirements("Ada", Time.FromHours(40)),
            new NurseRequirements("Grace", Time.FromHours(40))
        ];
        var patient = new PatientRequirements("Ben", Time.FromHours(2), 2);

        var result = Run(nurses, [patient]);

        Assert.Equal(2, result.Visits.Count);
        Assert.Single(result.Visits.Select(visit => visit.Nurse.Id).Distinct());
    }

    [Fact]
    public void Run_DuplicateNurseIds_RejectsAmbiguousSolverInput()
    {
        var sharedId = new NurseId(7000);
        var input = new ScheduleInput
        {
            Nurses =
            [
                new NurseRequirements("Ada", Time.FromHours(40), [true, true, true, true, true], sharedId),
                new NurseRequirements("Grace", Time.FromHours(40), [true, true, true, true, true], sharedId)
            ],
            Patients = [new PatientRequirements("Ben", Time.FromHours(1), 1)]
        };

        var exception = Assert.Throws<ArgumentException>(() => new SatRunner().Run(input));

        Assert.Contains("duplicate nurse ID", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Run_DuplicatePatientIds_RejectsAmbiguousSolverInput()
    {
        var sharedId = new PatientId(7000);
        var input = new ScheduleInput
        {
            Nurses = [new NurseRequirements("Ada", Time.FromHours(40))],
            Patients =
            [
                new PatientRequirements("Ben", Time.FromHours(1), 1, sharedId),
                new PatientRequirements("Chris", Time.FromHours(1), 1, sharedId)
            ]
        };

        var exception = Assert.Throws<ArgumentException>(() => new SatRunner().Run(input));

        Assert.Contains("duplicate patient ID", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ScheduleResult Run(
        List<NurseRequirements> nurses,
        List<PatientRequirements> patients) =>
        new SatRunner().Run(new ScheduleInput { Nurses = nurses, Patients = patients });
}
