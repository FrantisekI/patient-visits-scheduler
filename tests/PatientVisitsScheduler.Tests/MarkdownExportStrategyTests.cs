using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

namespace PatientVisitsScheduler.Tests;

public sealed class MarkdownExportStrategyTests : IDisposable
{
    private readonly string _markdownPath = Path.Combine(Path.GetTempPath(), $"schedule-{Guid.NewGuid():N}.md");

    [Fact]
    public void CreateNew_WritesSummaryAndVisitsInTheSameDisplayOrderAsExcel()
    {
        var ada = new NurseRequirements("Ada", Time.FromHours(40), [true, true, true, true, true], 1);
        var zoe = new NurseRequirements("Zoe", Time.FromHours(40), [true, true, true, true, true], 2);
        var ben = new PatientRequirements("Ben", Time.FromHours(1), 1, 1);
        var cora = new PatientRequirements("Cora | Smith", Time.FromHours(1), 1, 2);
        var schedule = new ScheduleResult(true,
        [
            new ScheduledVisit(0, zoe, ben, Time.FromHours(8), Time.FromHours(1)),
            new ScheduledVisit(1, ada, ben, Time.FromHours(9), Time.FromHours(1)),
            new ScheduledVisit(0, ada, cora, Time.FromMinutes(450), Time.FromHours(1))
        ], []);

        new MarkdownExportStrategy().CreateNew(_markdownPath, schedule, new ExportOptions(new DateOnly(2026, 1, 5)));

        var markdown = File.ReadAllText(_markdownPath);

        Assert.Contains("# Schedule overview", markdown);
        Assert.Contains("**Week starts (Monday):** 2026-01-05", markdown);
        Assert.Contains("**Scheduled visits:** 3", markdown);
        Assert.Contains("| Nurse Name | Workday Index (0-4) | Date | Start Time | End Time | Patient Name |", markdown);
        Assert.Contains("| Ada | 0 | 2026-01-05 (Mon) | 07:30 | 08:30 | Cora \\| Smith |", markdown);
        Assert.Contains("| Ada | 1 | 2026-01-06 (Tue) | 09:00 | 10:00 | Ben |", markdown);
        Assert.Contains("| Zoe | 0 | 2026-01-05 (Mon) | 08:00 | 09:00 | Ben |", markdown);
        Assert.True(markdown.IndexOf("| Ada | 0", StringComparison.Ordinal) < markdown.IndexOf("| Zoe | 0", StringComparison.Ordinal));
    }

    [Fact]
    public void Edit_IsNotSupported()
    {
        Assert.Throws<NotSupportedException>(() => new MarkdownExportStrategy().Edit(
            _markdownPath,
            new ScheduleResult(true, [], []),
            new ExportOptions(new DateOnly(2026, 1, 5))));
    }

    public void Dispose()
    {
        if (File.Exists(_markdownPath))
        {
            File.Delete(_markdownPath);
        }
    }
}
