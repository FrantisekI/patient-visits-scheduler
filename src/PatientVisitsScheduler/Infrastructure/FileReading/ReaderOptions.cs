namespace PatientVisitsScheduler.Infrastructure.FileReading;

public record ReaderOptions(
    string? SheetName = null
);