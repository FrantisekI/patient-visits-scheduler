using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Tests;

public class ModelsTests
{
    [Fact]
    public void ScheduledVisit_EndTime_IsStartTimePlusDuration()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(40));
        var patient = new PatientRequirements("Ben", Time.FromHours(1), 1);
        var visit = new ScheduledVisit(
            Day: 2,
            Nurse: nurse,
            Patient: patient,
            StartTime: Time.FromHours(9.5),
            Duration: Time.FromMinutes(90));

        Assert.Equal(Time.FromHours(11), visit.EndTime);
    }

    [Fact]
    public void ScheduledVisit_WithTheSameValues_HasRecordValueEquality()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(40));
        var patient = new PatientRequirements("Ben", Time.FromHours(1), 1);
        var first = new ScheduledVisit(0, nurse, patient, Time.FromHours(8), Time.FromMinutes(30));
        var second = new ScheduledVisit(0, nurse, patient, Time.FromHours(8), Time.FromMinutes(30));

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void ScheduleIssue_WithTheSameValues_HasRecordValueEquality()
    {
        var first = new ScheduleIssue("Patient", 12, "One visit is missing.");
        var second = new ScheduleIssue("Patient", 12, "One visit is missing.");

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void ScheduleResult_ExposesTheFeasibilityVisitsAndIssuesSuppliedByTheSolver()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(40));
        var patient = new PatientRequirements("Ben", Time.FromHours(1), 1);
        var visits = new List<ScheduledVisit>
        {
            new(0, nurse, patient, Time.FromHours(8), Time.FromMinutes(60))
        };
        var issues = new List<ScheduleIssue>
        {
            new("Patient", patient.Id, "Example issue")
        };

        var result = new ScheduleResult(IsFeasible: false, Visits: visits, Issues: issues);

        Assert.False(result.IsFeasible);
        Assert.Same(visits, result.Visits);
        Assert.Same(issues, result.Issues);
        Assert.Single(result.Visits);
        Assert.Single(result.Issues);
    }
}
