# Developer Guide

This guide describes the current implementation of Patient Visits Scheduler and
is intended as a starting point for contributors. The application reads nurse
availability and patient-care requirements, creates a weekly schedule, and
exports the resulting visits. The [top-level README](../README.md) is the
end-user guide; this document concentrates on the codebase.

## Prerequisites and commands

The solution targets **.NET 10**, so an appropriate .NET 10 SDK is required.
Normal build and test commands restore dependencies automatically. From the
repository root:

```sh
make build       # build src/src.sln
make test        # run xUnit tests
make run         # launch the Avalonia application
make coverage    # create coveragereport/index.html (requires ReportGenerator)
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

`ScheduleInput` holds lists of `NurseRequirements` and
`PatientRequirements`. A solver returns `ScheduleResult`: a feasibility flag,
`ScheduledVisit` records, and user-facing `ScheduleIssue` warnings. Input,
solver, and export implementations are selected by stable strategy keys rather
than being hard-coded into the UI.

When the user calculates a schedule, `UploadView` captures the selected
strategy keys and time limit, creates a cancellation token, and runs
`ScheduleCalculationService.Calculate` in a background task. The service reads
the input through a loader strategy, invokes a solver via `SatRunner`, and
returns the result to the UI. The results page can edit the source file when
the export strategy supports it, or create a new file; exporting also runs in a
background task.

## Domain model and solver

`AppData` contains the current scheduling constants: five workdays
(Monday-Friday), 30-minute slots, a 07:00-18:00 working window, an eight-hour
daily target, and 30 minutes of travel time between a nurse's visits. `Time`
stores minutes and rounds values down to the 30-minute quantile. Prefer `Time`
to raw minute integers in domain code.

Nurses have an ID, name, weekly working-time limit, and five availability
flags. Patients have an ID, name, required weekly care time, and a minimum
number of visits. IDs must be unique within their respective lists.

The built-in `BasicNursePatientSolverStrategy` builds a Google OR-Tools CP-SAT
model. It creates optional intervals for nurse/patient/day assignments and
enforces nurse availability, non-overlapping visits, 30-minute travel time,
and shared start times for a patient's visits on a day. It models patient visit
and care-time shortfalls and daily/weekly nurse overtime as penalized variables.
The objective prioritizes missed visits, then missing care time, then overtime,
so a constrained input can still return a useful schedule plus warnings.

The default solver time limit is two minutes. Cancellation is passed to CP-SAT
through a callback and cancellation-token registration; a cancelled calculation
does not return a partial result to the UI.

## Strategies and formats

All pluggable implementations implement `IStrategyType`, providing a stable
`Key` and display name. `StrategyRegistry<T>` rejects duplicate keys and can
replace an existing implementation, which is useful in tests.

### Input strategies

`IScheduleInputLoaderStrategy.Read` turns a file into `ScheduleInput`.
`LoaderStrategyRegistry` currently registers:

| Key | Format |
| --- | --- |
| `basic-read` | `.xlsx` workbook with the basic nurse/patient tables |
| `sqlite-read` | `.db`, `.sqlite`, or `.sqlite3` scheduler database |

The Excel reader selects a requested worksheet or the final worksheet by
default. It expects headers in row 1 and data from row 2:

| Columns | Data |
| --- | --- |
| A-H | Nurse ID, name, weekly minutes, Monday-Friday availability |
| J-M | Patient ID, name, required weekly minutes, minimum visit count |

IDs must be non-negative and unique; names and time/count fields are required.
Availability accepts blank/`0`/`false`/`no`/`ne` for unavailable and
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

For a new input format, implement `IScheduleInputLoaderStrategy`, validate the
file, construct `ScheduleInput`, and register it in `LoaderStrategyRegistry`.
For a new output format, implement `IScheduleExportStrategy`, specify which
existing-file extensions it can edit and its new-file extension if applicable,
then register it in `ExportStrategyRegistry`. Add focused parsing or rendering
tests and keep keys stable.

To add a solver, implement `ISolverConstraintsStrategy`, respect the supplied
time limit and cancellation token, return meaningful `ScheduleIssue` values,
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
behavior, exporters, calculation service, and solver edge cases. Use a small
fixture or a file under `test-data` for new format or regression tests.

Before submitting a change:

- run `make build` and `make test`;
- manually exercise UI changes with `make run`;
- add or update tests alongside behavior changes;
- update the README for changed user behavior and this guide for changed
  architecture or extension points;
- do not commit generated `artifacts`, coverage reports, `bin`, or `obj`.

## Current limitations

Travel time is a global constant rather than a patient-specific matrix. Break
constants exist in `AppData` but are not modelled as solver constraints. The
solver covers Monday-Friday only, frontend settings are not persisted between
runs, and the solver screen is indeterminate even though the calculation
service has progress-stage types. These are suitable areas for future work.
