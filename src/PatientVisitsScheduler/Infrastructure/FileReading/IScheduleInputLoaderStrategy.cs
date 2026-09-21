using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.FileReading;

public interface IScheduleInputLoaderStrategy: IStrategyType
{
    public string[] SupportedExtensions { get; }
    
    public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null);

}