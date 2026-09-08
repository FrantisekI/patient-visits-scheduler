using System.Diagnostics.CodeAnalysis;
using Google.OrTools.Sat;

namespace PatientVisitsScheduler.OrToolsTutorial;

[ExcludeFromCodeCoverage]
public static class SchedulingMachines
{
    private class AssignedTask(int jobId, int taskId, int start, int duration)
        : IComparable
    {
        public readonly int JobId = jobId;
        public readonly int TaskId = taskId;
        public readonly int Start = start;
        public readonly int Duration = duration;

        public int CompareTo(object? obj)
        {
            if (obj == null)
                return 1;

            AssignedTask? otherTask = obj as AssignedTask;
            if (otherTask != null)
            {
                if (this.Start != otherTask.Start)
                    return this.Start.CompareTo(otherTask.Start);
                else
                    return this.Duration.CompareTo(otherTask.Duration);
            }
            else
                throw new ArgumentException("Object is not a Temperature");
        }
    }
    
    public static void RunMachines(String[] args)
    {
        var allJobs =
            new[] {
                    new[] {
                            // job0
                            new { machine = 0, duration = 3 }, // task0
                            new { machine = 1, duration = 2 }, // task1
                            new { machine = 2, duration = 2 }, // task2
                        }
                        .ToList(),
                    new[] {
                            // job1
                            new { machine = 0, duration = 2 }, // task0
                            new { machine = 2, duration = 1 }, // task1
                            new { machine = 1, duration = 4 }, // task2
                        }
                        .ToList(),
                    new[] {
                            // job2
                            new { machine = 1, duration = 4 }, // task0
                            new { machine = 2, duration = 3 }, // task1
                        }
                        .ToList(),
                }
                .ToList();

        int numMachines = 0;
        foreach (var job in allJobs)
        {
            foreach (var task in job)
            {
                numMachines = Math.Max(numMachines, 1 + task.machine);
            }
        }
        int[] allMachines = Enumerable.Range(0, numMachines).ToArray();

        // Computes horizon dynamically as the sum of all durations.
        int horizon = 0;
        foreach (var job in allJobs)
        {
            foreach (var task in job)
            {
                horizon += task.duration;
            }
        }
        
        CpModel model = new CpModel();
        
        Dictionary<Tuple<int, int>, Tuple<IntVar, IntVar, IntervalVar>> allTasks =
            new Dictionary<Tuple<int, int>, Tuple<IntVar, IntVar, IntervalVar>>(); // (start, end, duration)
        Dictionary<int, List<IntervalVar>> machineToIntervals = new Dictionary<int, List<IntervalVar>>();
        for (int jobId = 0; jobId < allJobs.Count(); ++jobId)
        {
            var job = allJobs[jobId];
            for (int taskId = 0; taskId < job.Count(); ++taskId)
            {
                var task = job[taskId];
                String suffix = $"_{jobId}_{taskId}";
                IntVar start = model.NewIntVar(0, horizon, "start" + suffix);
                IntVar end = model.NewIntVar(0, horizon, "end" + suffix);
                IntervalVar interval = model.NewIntervalVar(start, task.duration, end, "interval" + suffix);
                var key = Tuple.Create(jobId, taskId);
                allTasks[key] = Tuple.Create(start, end, interval);
                if (!machineToIntervals.ContainsKey(task.machine))
                {
                    machineToIntervals.Add(task.machine, new List<IntervalVar>());
                }
                machineToIntervals[task.machine].Add(interval);
            }
        }
        
        // Create and add disjunctive constraints.
        foreach (int machine in allMachines)
        {
            model.AddNoOverlap(machineToIntervals[machine]);
        }

        // Precedences inside a job.
        for (int jobId = 0; jobId < allJobs.Count(); ++jobId)
        {
            var job = allJobs[jobId];
            for (int taskId = 0; taskId < job.Count() - 1; ++taskId)
            {
                var key = Tuple.Create(jobId, taskId);
                var nextKey = Tuple.Create(jobId, taskId + 1);
                model.Add(allTasks[nextKey].Item1 >= allTasks[key].Item2);
            }
        }
        
        // Makespan objective.
        IntVar objVar = model.NewIntVar(0, horizon, "makespan");

        List<IntVar> ends = new List<IntVar>();
        for (int jobId = 0; jobId < allJobs.Count(); ++jobId)
        {
            var job = allJobs[jobId];
            var key = Tuple.Create(jobId, job.Count() - 1);
            ends.Add(allTasks[key].Item2);
        }
        model.AddMaxEquality(objVar, ends);
        model.Minimize(objVar);
        
        CpSolver solver = new CpSolver();
        CpSolverStatus status = solver.Solve(model);
        Console.WriteLine($"Solve status: {status}");
        
        
        if (status == CpSolverStatus.Optimal || status == CpSolverStatus.Feasible)
        {
            Console.WriteLine("Solution:");

            Dictionary<int, List<AssignedTask>> assignedJobs = new Dictionary<int, List<AssignedTask>>();
            for (int jobId = 0; jobId < allJobs.Count(); ++jobId)
            {
                var job = allJobs[jobId];
                for (int taskId = 0; taskId < job.Count(); ++taskId)
                {
                    var task = job[taskId];
                    var key = Tuple.Create(jobId, taskId);
                    int start = (int)solver.Value(allTasks[key].Item1);
                    if (!assignedJobs.ContainsKey(task.machine))
                    {
                        assignedJobs.Add(task.machine, new List<AssignedTask>());
                    }
                    assignedJobs[task.machine].Add(new AssignedTask(jobId, taskId, start, task.duration));
                }
            }

            // Create per machine output lines.
            String output = "";
            foreach (int machine in allMachines)
            {
                // Sort by starting time.
                assignedJobs[machine].Sort();
                String solLineTasks = $"Machine {machine}: ";
                String solLine = "           ";

                foreach (var assignedTask in assignedJobs[machine])
                {
                    String name = $"job_{assignedTask.JobId}_task_{assignedTask.TaskId}";
                    // Add spaces to output to align columns.
                    solLineTasks += $"{name,-15}";

                    String solTmp = $"[{assignedTask.Start},{assignedTask.Start+assignedTask.Duration}]";
                    // Add spaces to output to align columns.
                    solLine += $"{solTmp,-15}";
                }
                output += solLineTasks + "\n";
                output += solLine + "\n";
            }
            // Finally print the solution found.
            Console.WriteLine($"Optimal Schedule Length: {solver.ObjectiveValue}");
            Console.WriteLine($"\n{output}");
        }
        else
        {
            Console.WriteLine("No solution found.");
        }
        
    }
    
    
}