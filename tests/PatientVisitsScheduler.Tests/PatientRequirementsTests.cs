using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Tests;

public class PatientRequirementsTests
{
    [Fact]
    public void VisitDuration_ForEvenlyDivisibleWeeklyRequirement_MatchesTheWeeklyTotal()
    {
        var patient = new PatientRequirements("Ben", Time.FromMinutes(180), 3);

        Assert.Equal(Time.FromMinutes(60), patient.GetOneVisitDuration());
        Assert.Equal(patient.MinVisitsTimePerWeek, patient.GetRequiredVisitDuration());
    }

    [Fact]
    public void VisitDuration_ForNonDivisibleWeeklyRequirement_StillMatchesTheWeeklyTotal()
    {
        var patient = new PatientRequirements("Ben", Time.FromMinutes(120), 3);

        Assert.Equal(patient.MinVisitsTimePerWeek, patient.GetRequiredVisitDuration());
    }

    [Fact]
    public void Constructor_WithExplicitHighId_AdvancesSubsequentGeneratedIds()
    {
        var explicitId = new PatientId(10_000);
        var importedPatient = new PatientRequirements("Imported", Time.FromHours(1), 1, explicitId);

        var generatedPatient = new PatientRequirements("Generated", Time.FromHours(1), 1);

        Assert.Equal(explicitId, importedPatient.Id);
        Assert.True(generatedPatient.Id > explicitId);
    }

    [Fact]
    public void Constructor_WithLowerExplicitId_DoesNotMoveGeneratedIdSequenceBackwards()
    {
        _ = new PatientRequirements("High imported patient", Time.FromHours(1), 1, 10_000);
        var beforeImport = new PatientRequirements("Before", Time.FromHours(1), 1);
        _ = new PatientRequirements("Older", Time.FromHours(1), 1, 0);
        var afterImport = new PatientRequirements("After", Time.FromHours(1), 1);

        Assert.True(afterImport.Id > beforeImport.Id);
    }

    [Fact]
    public void PatientId_ConversionsArithmeticComparisonAndFormatting_WorkAsValueType()
    {
        PatientId id = 7;

        Assert.Equal(7, (int)id);
        Assert.Equal(new PatientId(8), ++id);
        Assert.Equal(new PatientId(11), id + 3);
        Assert.True(id > new PatientId(7));
        Assert.True(id >= new PatientId(8));
        Assert.True(new PatientId(7) < id);
        Assert.True(new PatientId(7) <= id);
        Assert.Equal(0, id.CompareTo(new PatientId(8)));
        Assert.Equal("8", id.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithNonPositiveVisitCount_ThrowsArgumentOutOfRangeException(int visitCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PatientRequirements("Ben", Time.FromMinutes(60), visitCount));
    }

    [Fact]
    public void Constructor_WhenWeeklyTimeCannotGiveEveryVisitOneSlot_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new PatientRequirements("Ben", Time.FromMinutes(30), 2));
    }

}
