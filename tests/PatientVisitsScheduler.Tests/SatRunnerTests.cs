using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Solving;
using PatientVisitsScheduler.Sat;

namespace PatientVisitsScheduler.Tests;

using Xunit;
using PatientVisitsScheduler;
using Google.OrTools.Sat;

public class SatRunnerTests
{
    [Fact]
    public void Run_SelectedStrategy_ForwardsTheExactInputAndCancellationToken()
    {
        var expected = new ScheduleResult(true, [], []);
        var strategy = new RecordingSolverStrategy("test-solver", expected);
        var registry = new SolverStrategyRegistry();
        registry.Register(strategy);
        var input = CreateMinimalInput();
        using var cancellation = new CancellationTokenSource();

        var result = new SatRunner(registry).Run(input, cancellation.Token, strategy.Key);

        Assert.Same(expected, result);
        Assert.Same(input, strategy.ReceivedInput);
        Assert.Equal(cancellation.Token, strategy.ReceivedCancellationToken);
        Assert.Equal(TimeSpan.FromMinutes(2), strategy.ReceivedMaximumExecutionTime);
        Assert.Equal(1, strategy.CallCount);
    }

    [Fact]
    public void Run_PreCancelledToken_IsStillForwardedToTheSelectedStrategy()
    {
        var strategy = new RecordingSolverStrategy("test-solver", new ScheduleResult(true, [], []));
        var registry = new SolverStrategyRegistry();
        registry.Register(strategy);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        _ = new SatRunner(registry).Run(CreateMinimalInput(), cancellation.Token, strategy.Key);

        Assert.True(strategy.ReceivedCancellationToken.IsCancellationRequested);
    }

    [Fact]
    public void Run_UnknownStrategy_ThrowsBeforeInvokingAnyRegisteredStrategy()
    {
        var strategy = new RecordingSolverStrategy("test-solver", new ScheduleResult(true, [], []));
        var registry = new SolverStrategyRegistry();
        registry.Register(strategy);

        var exception = Assert.Throws<ArgumentException>(() =>
            new SatRunner(registry).Run(CreateMinimalInput(), strategyKey: "missing-solver"));

        Assert.Equal("key", exception.ParamName);
        Assert.Contains("missing-solver", exception.Message);
        Assert.Equal(0, strategy.CallCount);
    }

    [Fact]
    public void PatientRequirements_CalculatesVisitDurationsCorrectly()
    {
        // 5 hours total weekly care across 5 visits = 1 hour per visit
        var patient = new PatientRequirements("Test Patient", Time.FromHours(5), 5);

        Assert.Equal(Time.FromHours(1), patient.GetOneVisitDuration());
        Assert.Equal(Time.FromHours(5), patient.GetRequiredVisitDuration());
    }

    [Fact]
    public void SatRunner_NonDivisibleWeeklyRequirement_SchedulesTheFullRequiredDuration()
    {
        var patient = new PatientRequirements("Patient", Time.FromMinutes(120), 3);
        var input = new ScheduleInput
        {
            Nurses = [new NurseRequirements("Nurse", Time.FromHours(40))],
            Patients = [patient]
        };

        var result = new SatRunner().Run(input);

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Issues);
        Assert.Equal(patient.MinVisitsCount, result.Visits.Count);
        Assert.Equal(
            patient.MinVisitsTimePerWeek,
            result.Visits.Aggregate(Time.FromMinutes(0), (total, visit) => total + visit.Duration));
        Assert.Equal(
            [30, 30, 60],
            result.Visits
                .Select(visit => visit.Duration.TotalMinutes)
                .OrderBy(duration => duration)
                .ToArray());
    }

    [Fact]
    public void SatRunner_FullySatisfiableScenario_ReturnsAValidCompleteSchedule()
    {
        var nurses = new List<NurseRequirements>
        {
            new NurseRequirements("Nurse A", Time.FromHours(40)),
            new NurseRequirements("Nurse B", Time.FromHours(40))
        };

        var patients = new List<PatientRequirements>
        {
            new PatientRequirements("Patient 1", Time.FromHours(2), 2),
            new PatientRequirements("Patient 2", Time.FromHours(3), 3)
        };

        var runner = new SatRunner();
        var status = runner.Run(new ScheduleInput { Nurses = nurses, Patients = patients });

        Assert.True(status.IsFeasible);
        Assert.Empty(status.Issues);
        Assert.Equal(patients.Sum(patient => patient.MinVisitsCount), status.Visits.Count);

        Assert.All(status.Visits, visit =>
        {
            Assert.Contains(visit.Nurse, nurses);
            Assert.Contains(visit.Patient, patients);
            Assert.InRange(visit.Day, 0, AppData.WorkDaysPerWeek - 1);
            Assert.True(visit.Nurse.AvailableDays[visit.Day]);
            Assert.True(visit.StartTime >= AppData.MinWorkDayStart);
            Assert.True(visit.EndTime <= AppData.MaxWorkDayEnd);
            Assert.Equal(visit.Patient.GetOneVisitDuration(), visit.Duration);
        });

        foreach (var patient in patients)
        {
            var patientVisits = status.Visits.Where(visit => visit.Patient.Id == patient.Id).ToList();
            Assert.Equal(patient.MinVisitsCount, patientVisits.Count);
            Assert.Equal(patientVisits.Count, patientVisits.Select(visit => visit.Day).Distinct().Count());
        }

        foreach (var dailyVisits in status.Visits.GroupBy(visit => (visit.Nurse.Id, visit.Day)))
        {
            var orderedVisits = dailyVisits.OrderBy(visit => visit.StartTime).ToList();
            for (var index = 1; index < orderedVisits.Count; index++)
            {
                var previous = orderedVisits[index - 1];
                var current = orderedVisits[index];
                Assert.True(
                    previous.EndTime + AppData.MovingTimeDuration <= current.StartTime,
                    "Visits for the same nurse must not overlap and must include travel time.");
            }
        }
    }

    [Fact]
    public void SatRunner_NurseAvailableOnlyOnMonday_UsesMondayAndLeavesTravelTimeBetweenVisits()
    {
        var nurses = new List<NurseRequirements>
        {
            new("Monday nurse", Time.FromHours(8), [true, false, false, false, false])
        };
        var patients = new List<PatientRequirements>
        {
            new("Patient A", Time.FromHours(1), 1),
            new("Patient B", Time.FromHours(1), 1)
        };

        var result = new SatRunner().Run(new ScheduleInput { Nurses = nurses, Patients = patients });

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Issues);
        Assert.Equal(2, result.Visits.Count);
        Assert.All(result.Visits, visit =>
        {
            Assert.Equal(nurses[0].Id, visit.Nurse.Id);
            Assert.Equal(0, visit.Day);
            Assert.True(visit.Nurse.AvailableDays[visit.Day]);
        });

        var orderedVisits = result.Visits.OrderBy(visit => visit.StartTime).ToList();
        Assert.True(
            orderedVisits[0].EndTime + AppData.MovingTimeDuration <= orderedVisits[1].StartTime,
            "Two Monday visits assigned to one nurse must include the travel-time gap.");
    }

    [Fact]
    public void SatRunner_MoreVisitsThanDays_ReturnsFeasibleScheduleWithPatientShortfall()
    {
        // Require 6 visits in a 5-workday week (at most 1 visit per day is allowed)
        var nurses = new List<NurseRequirements>
        {
            new NurseRequirements("Nurse 1", Time.FromHours(40))
        };

        var patients = new List<PatientRequirements>
        {
            new PatientRequirements("Patient Impossible", Time.FromHours(12), 6)
        };

        var runner = new SatRunner();
        var status = runner.Run(new ScheduleInput { Nurses = nurses, Patients = patients });

        Assert.True(status.IsFeasible);
        Assert.Equal(AppData.WorkDaysPerWeek, status.Visits.Count);

        Assert.Contains(status.Issues, issue =>
            issue.Subject == "Patient" &&
            issue.Id == patients[0].Id.Value &&
            issue.Message.Contains("1 fewer visit"));
        Assert.Contains(status.Issues, issue =>
            issue.Subject == "Patient" &&
            issue.Id == patients[0].Id.Value &&
            issue.Message.Contains("02:00 less care time"));
    }

    [Fact]
    public void SatRunner_NurseOvercapacity_ReturnsFeasibleScheduleWithCapacityIssues()
    {
        // 1 nurse available, but total patient visit duration exceeds max daily working window (07:00 to 18:00 = 11 hours/day)
        var nurses = new List<NurseRequirements>
        {
            new NurseRequirements("Solo Nurse", Time.FromHours(40))
        };

        // 3 patients each requiring 5 visits of 5 hours = 15 hours per day needed on 1 nurse
        var patients = new List<PatientRequirements>
        {
            new PatientRequirements("Patient Heavy A", Time.FromHours(25), 5),
            new PatientRequirements("Patient Heavy B", Time.FromHours(25), 5),
            new PatientRequirements("Patient Heavy C", Time.FromHours(25), 5)
        };

        var runner = new SatRunner();
        var status = runner.Run(new ScheduleInput { Nurses = nurses, Patients = patients });

        Assert.True(status.IsFeasible);
        Assert.NotEmpty(status.Visits);
        Assert.Contains(status.Issues, issue => issue.Subject == "Patient");
        Assert.Contains(status.Issues, issue =>
            issue.Subject == "Nurse" && issue.Id == nurses[0].Id.Value);
    }

    [Fact]
    public void SatRunner_HardLargeScenario_SolvesUnderLoad()
    {
        // 15 nurses and 45 patients requiring dense scheduling
        var nurses = new List<NurseRequirements>();
        for (int i = 1; i <= 15; i++)
        {
            nurses.Add(new NurseRequirements($"Nurse #{i}", Time.FromHours(40)));
        }

        var patients = new List<PatientRequirements>();
        for (int i = 1; i <= 45; i++)
        {
            int visits = (i % 5) + 1; // 1 to 5 visits per week
            double totalHours = visits * 1.5; // 1.5 hours per visit
            patients.Add(new PatientRequirements($"Patient #{i}", Time.FromHours(totalHours), visits));
        }

        var runner = new SatRunner();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        
        var status = runner.Run(new ScheduleInput { Nurses = nurses, Patients = patients }, maximumExecutionTime: TimeSpan.FromMilliseconds(20_000));
        
        watch.Stop();
        
        Assert.True(status.IsFeasible);
        Assert.Empty(status.Issues);
        Assert.True(watch.ElapsedMilliseconds < 30_000, $"Solver took too long: {watch.ElapsedMilliseconds} ms");
    }

    private static ScheduleInput CreateMinimalInput() => new()
    {
        Nurses = [new NurseRequirements("Nurse", Time.FromHours(40))],
        Patients = [new PatientRequirements("Patient", Time.FromHours(1), 1)]
    };

    private sealed class RecordingSolverStrategy(string key, ScheduleResult result) : ISolverConstraintsStrategy
    {
        public string Key => key;
        public string DisplayName => "Recording solver";
        public int CallCount { get; private set; }
        public ScheduleInput? ReceivedInput { get; private set; }
        public CancellationToken ReceivedCancellationToken { get; private set; }
        public TimeSpan? ReceivedMaximumExecutionTime { get; private set; }

        public ScheduleResult Solve(
            ScheduleInput input,
            CancellationToken cancellationToken = default,
            TimeSpan? maximumExecutionTime = null)
        {
            CallCount++;
            ReceivedInput = input;
            ReceivedCancellationToken = cancellationToken;
            ReceivedMaximumExecutionTime = maximumExecutionTime;
            return result;
        }
    }
}
