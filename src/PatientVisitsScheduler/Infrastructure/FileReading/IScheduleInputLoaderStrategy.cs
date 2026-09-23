using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.FileReading;

public interface IScheduleInputLoaderStrategy: IStrategyType
{
    public string[] SupportedExtensions { get; }
    
    /// <summary>
    /// Load requirements on the schedule from a given file
    /// </summary>
    /// <param name="filePath">Path to the file you want to read from (extension need to match SupportedExtensions)</param>
    /// <param name="readerOptions">Additional strategy options (like sheet name)</param>
    /// <returns></returns>
    public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null);

}