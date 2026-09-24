# Developer Guide

This guide describes the current implementation of Patient Visits Scheduler and
is intended as a starting point for contributors. The application reads nurse
availability and patient-care requirements, creates a weekly schedule, and
exports the resulting visits. The [top-level README](../README.md) is the
end-user guide; this document concentrates on the codebase.

## Prerequisites and commands

You need the .NET 10 SDK and C# to build and run the application.

It also uses some NuGet packages:
- Google.OrTools for the CP-SAT solver.
- Avalonia for the desktop UI.
- Microsoft.Data.Sqlite for SQLite database access.

These dependencies are installed automatically by running:
```sh
dotnet restore src/src.sln
```

For convenience, the repository includes a `Makefile` with common commands:

```sh
make build       # build src/src.sln
make test        # run xUnit tests
make run         # launch the Avalonia application
make coverage    # create coveragereport/index.html (requires ReportGenerator)
make avalonia    # generate Avalonia XAML code-behind files (requires Avalonia for .NET CLI) You need to specify LOCATION that represents where to store the generated files, e.g. LOCATION=cs make avalonia
make publish     # make self-contained Windows and Linux bundles
```

`make publish` writes complete directories to
`artifacts/PatientVisitsScheduler-win-x64` and
`artifacts/PatientVisitsScheduler-linux-x64`. Distribute each directory whole,
because it contains the .NET runtime and native OR-Tools dependencies.

## Repository structure

| Path | Purpose |
| --- | --- |
| `src/PatientVisitsScheduler` | Scheduling/domain library, readers and writers, SQLite persistence, and CP-SAT solver. |
| `src/AvaloniaFrontend` | Avalonia desktop application, XAML views, view models, and resources. |
| `tests/PatientVisitsScheduler.Tests` | xUnit tests for the scheduling library. |
| `test-data` | Valid, invalid, and suboptimal Excel/SQLite inputs for tests and manual checks. |
| `docs` | Developer and UI-design documentation. |
| `spec` | Project specification material. |
| `artifacts` | Generated publish output, not source material. |

`src/src.sln` contains the `PatientVisitsScheduler` class library, the
`AvaloniaFrontend` executable, and the test project. The frontend references
the library; the library does not depend on Avalonia.

## Architecture and calculation flow

```text
Avalonia views and view models
             |
             v
ScheduleCalculationService / ScheduleFileManager
             |
             +--> input-loader registry --> ScheduleInput
             +--> solver registry -------> ScheduleResult
             +--> export registry -------> file/database
```

- `ScheduleInput` holds lists of `NurseRequirements` and
`PatientRequirements`. 
- A solver returns `ScheduleResult`: a feasibility flag,
`ScheduledVisit` records, and user-facing `ScheduleIssue` warnings. 
- Input, solver, and export implementations are selected by stable strategy keys rather
than being hard-coded into the UI.

When the user calculates a schedule, `UploadView` captures the selected
strategy keys and time limit, creates a cancellation token, and runs
`ScheduleCalculationService.Calculate` in a background task. This task can be canceled by the user. The service reads
the input through a loader strategy, invokes a solver via `SatRunner`, and
returns the result to the UI. The results page can edit the source file when
the export strategy supports it, or create a new file.

## Domain model and solver

`AppData` contains the current scheduling constants: 
- Trivial constants like how many days in a week, how many hours in a day
- the most interesting for you would be time quantile determining to which precision the time is rounded - smaller quantile leads to longer solving times.

Nurses have an ID, name, weekly working-time limit, and five availability
flags. Patients have an ID, name, required weekly care time, and a minimum
number of visits. IDs must be unique within their respective lists. The IDs are strongly typed to make dictionary lookups in the solver safe.

The built-in `BasicNursePatientSolverStrategy` builds a Google OR-Tools CP-SAT
model. It creates optional intervals for nurse/patient/day assignments and
enforces nurse availability, non-overlapping visits, 30-minute travel time,
and shared start times for a patient's visits on a day. It models patient visit
and care-time shortfalls and daily/weekly nurse overtime as penalized variables.
The objective prioritizes missed visits, then missing care time, then overtime,
so a constrained input can still return a useful schedule plus warnings.

If you want to have different preferences, I would advice adding a new solver strategy instead of changing the existing one.

The default solver time limit is two minutes. Cancellation is passed to CP-SAT
through a callback and cancellation-token registration; a cancelled calculation
does not return a partial result to the UI.

## Strategies and formats

All pluggable implementations implement `IStrategyType`, providing a stable
`Key` and display name. `StrategyRegistry<T>` rejects duplicate keys and can
replace an existing implementation, which is useful in tests.

### Input strategies

`IScheduleInputLoaderStrategy.Read` parses constraints from a file into `ScheduleInput` object.
`LoaderStrategyRegistry` currently registers:

| Key | Format |
| --- | --- |
| `basic-read` | `.xlsx` workbook with the basic nurse/patient tables |
| `sqlite-read` | `.db`, `.sqlite`, or `.sqlite3` scheduler database |

The Excel reader selects a requested worksheet (currently the frontend does't support selecting a worksheet) or the final worksheet by
default. It expects headers in row 1 and data from row 2:

| A | B | C | D | E | F | G | H | I | J | K | L | M |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Id | Name | WeeklyMinutes | Mon | Tue | Wed | Thu | Fri | | Id | Name | TotalMinutes | MinVisits |

- IDs must be non-negative and unique; 
- names and time/count fields are required.
- Availability accepts blank/`0`/`false`/`no`/`ne` for unavailable and
`1`/`true`/`x`/`yes`/`ano` for available. Values are ultimately subject to the
30-minute time-slot model.

SQLite uses `nurses`, `nurse_availabilities`, `patients`, and
`scheduled_visits`. The expected columns are defined in `SqliteStorage`; day
values use `0` for Monday through `4` for Friday.

### Export strategies

`IScheduleExportStrategy` distinguishes editing an existing file from creating
a new one. `ExportStrategyRegistry` currently provides:

| Key | Output |
| --- | --- |
| `basic-dump` | Flat visit table in a new or existing `.xlsx` worksheet |
| `excel-nurse-timeline` | Nurse timeline in a new or existing `.xlsx` worksheet |
| `markdown` | New Markdown file |
| `html-nurse-timeline` | New HTML nurse timeline |
| `sqlite-write` | Replaces `scheduled_visits` in an existing SQLite database |

`ExportOptions` supplies the Monday date used to render day indices and a
preferred worksheet name. When omitted, `ScheduleFileManager` selects the
current week's Monday.

### Adding a format or strategy

The intended location for strategies is [`src/PatientVisitsScheduler/Infrastructure`](../src/PatientVisitsScheduler/Infrastructure) in the nested folders find `Strategies` directory.

If you want to introduce more variables to the constraints, you need to add them to the `ScheduleInput` class. Even if you don't use all of them, please dont remove any of the existing fields, because other strategies might use them.

For a new **input** format, implement `IScheduleInputLoaderStrategy`, and register it in `LoaderStrategyRegistry` constructor.

For a new **output** format, implement `IScheduleExportStrategy`, specify which
existing-file extensions it can edit and its new-file extension if applicable,
then register it in `ExportStrategyRegistry`.

To add a solver, implement `ISolverConstraintsStrategy`, respect the supplied
time limit and cancellation token (it is there not to have random infinite threads in user's system), return meaningful `ScheduleIssue` values,
and register it in `SolverStrategyRegistry`.

## Frontend and localization

`Program` starts Avalonia's classic desktop lifetime. `App` loads XAML, creates
`LocalizationService`, selects Czech (`cs`) at startup, and sets
`MainViewModel` as the main-window data context. `ViewLocator` maps view models
to XAML views.

`MainViewModel` owns selected strategies, time limit, language, settings state,
cancellation state, and the current page. The primary page models are
`UploadViewModel`, `SolverRunningViewModel`, `ResultsViewModel`, and
`CalculationErrorViewModel`. Views use code-behind for file pickers,
drag-and-drop, and starting background work; scheduling and file logic belongs
in the library rather than in a view.

Localized strings are `.resx` files in `src/AvaloniaFrontend/Lang`:
`Resources.resx` is the default and `Resources.cs.resx` is Czech.
`LocalizationService` changes the active resource culture, updates thread
cultures, and refreshes bindings. To add a language, add its resource file,
add a `LanguageOption` in `MainViewModel`, and translate every key.

## Testing and contribution checklist

Tests cover the domain model, time quantization, registries, Excel/SQLite
behavior, exporters, calculation service, and solver edge cases. For manual testing, there are few files in `test-data` directory which you can use by selecting them while running the application.

- run `make test`;
- manually exercise UI changes with `make run`;
- add or update tests alongside behavior changes;
- update the README for changed user behavior and this guide for changed
  architecture or extension points;
- do not commit generated `artifacts`, coverage reports, `bin`, or `obj`.

## Current limitations

Travel time is a global constant rather than a patient-specific matrix. 

Break constants exist in `AppData` but are not modelled as solver constraints With current design of solver, it would be hard to implement breaks. and they can be easily be done afterwards manually.

The solver covers Monday-Friday only (this is a design choice).

While the application UI can switch languages, the error reporting is done only in 1 language (English), I haven't come up with a good way to include both multiple strategies reporting different errors and multiple languages which are stored inside dedicated resource files.

