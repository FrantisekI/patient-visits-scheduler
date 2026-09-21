using PatientVisitsScheduler.Infrastructure.FileReading.Strategies;
using PatientVisitsScheduler.Infrastructure.Solving.Strategies;

namespace PatientVisitsScheduler.Infrastructure.Solving;

public class SolverStrategyRegistry: StrategyRegistry<ISolverConstraintsStrategy>
{
    public SolverStrategyRegistry()
    {
        Register(new BasicNursePatientSolverStrategy());
    }
}