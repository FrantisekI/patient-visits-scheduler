using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Tests;

public class NurseRequirementsTests
{
    [Fact]
    public void Constructor_WithoutAvailability_MakesNurseAvailableOnEveryWorkday()
    {
        var nurse = new NurseRequirements("Ada", Time.FromHours(40));

        Assert.Equal(AppData.WorkDaysPerWeek, nurse.AvailableDays.Length);
        Assert.All(nurse.AvailableDays, Assert.True);
    }

    [Fact]
    public void Constructor_WithExplicitHighId_AdvancesSubsequentGeneratedIds()
    {
        var explicitId = new NurseId(10_000);
        var explicitNurse = new NurseRequirements(
            "Imported nurse",
            Time.FromHours(40),
            [true, true, true, true, true],
            explicitId);

        var generatedNurse = new NurseRequirements("New nurse", Time.FromHours(40));

        Assert.Equal(explicitId, explicitNurse.Id);
        Assert.True(generatedNurse.Id > explicitId);
    }

    [Fact]
    public void Constructor_WithLowerExplicitId_DoesNotMoveGeneratedIdSequenceBackwards()
    {
        _ = new NurseRequirements(
            "High imported nurse",
            Time.FromHours(40),
            [true, true, true, true, true],
            10_000);
        var beforeImport = new NurseRequirements("Before import", Time.FromHours(40));
        _ = new NurseRequirements(
            "Older imported nurse",
            Time.FromHours(40),
            [true, true, true, true, true],
            0);

        var afterImport = new NurseRequirements("After import", Time.FromHours(40));

        Assert.True(afterImport.Id > beforeImport.Id);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public void Constructor_WithAvailabilityNotMatchingWorkweek_ThrowsArgumentException(int availabilityLength)
    {
        var availability = Enumerable.Repeat(true, availabilityLength).ToArray();

        var exception = Assert.Throws<ArgumentException>(() =>
            new NurseRequirements("Ada", Time.FromHours(40), availability));

        Assert.Equal("availableDays", exception.ParamName);
        Assert.Contains("exactly", exception.Message);
    }

    [Fact]
    public void Constructor_WithNullAvailability_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new NurseRequirements("Ada", Time.FromHours(40), null!));

        Assert.Equal("availableDays", exception.ParamName);
    }

    [Fact]
    public void NurseId_ConversionsArithmeticComparisonAndFormatting_WorkAsValueType()
    {
        NurseId id = 7;

        Assert.Equal(7, (int)id);
        Assert.Equal(new NurseId(8), ++id);
        Assert.Equal(new NurseId(11), id + 3);
        Assert.True(id > new NurseId(7));
        Assert.True(id >= new NurseId(8));
        Assert.True(new NurseId(7) < id);
        Assert.True(new NurseId(7) <= id);
        Assert.Equal(0, id.CompareTo(new NurseId(8)));
        Assert.Equal("8", id.ToString());
    }
}
