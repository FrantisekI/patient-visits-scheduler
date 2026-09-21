using PatientVisitsScheduler.Infrastructure.FileReading.Strategies;

namespace PatientVisitsScheduler.Infrastructure.FileReading;

public class LoaderStrategyRegistry: StrategyRegistry<IScheduleInputLoaderStrategy>
{
    public LoaderStrategyRegistry()
    {
        Register(new NursePatientBasicReadingStrategy());
    }
}