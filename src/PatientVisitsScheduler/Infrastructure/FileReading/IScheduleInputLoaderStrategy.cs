using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.FileReading;

public interface IScheduleInputLoaderStrategy: IStrategyType
{
    public string[] SupportedExtensions { get; }
    string Key { get; }
    string DisplayName { get; }
    
    public ScheduleInput Read(string filePath);

}