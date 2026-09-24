
# Patient Visits Scheduler

This application is designed to create schedules for patient visits by nurses. When each nurse and each patient has a defined availability and preferences, we need to find a schedule that suits as much of them as possible. This is exactly the place where this application comes in.

As an input you can use Excel files or SQLite database files. If you know programming, you can even create your own input loader strategy.

Then you wait for the solver to find a solution (it might take a while) and export the schedule to any of the supported formats.

Sometimes the perfect solution is not possible, which is why you get warnings about what would need to be changed in order to get a perfect solution.

## Features

- Create a schedule for patient visits by nurses
- Support for multiple input formats (Excel, SQLite)
- Export schedules to multiple formats (Excel, SQLite)

## Requirements

The application has been tested on Fedora Linux, Ubuntu Linux, and Microsoft Windows.

When using a bundled release, no separate .NET runtime or other installation is required. The bundled application contains everything needed to run it. Use the bundle corresponding to your operating system and CPU architecture.

## Installation

Download the bundled release for your operating system and extract it if it is archived. The bundle contains everything needed to run the application.

## Starting the Application

Run the application executable from the extracted bundle. On Windows, double-click `PatientVisitScheduler.exe`. On Linux, run the `PatientVisitScheduler` executable from a terminal or file manager. The main window opens on the input-file screen.

For starters you can choose one of the example input files from the `test-data` directory and hit the **Calculate Schedule** button.

## User Interface

The application uses a single main window with the following areas and screens:

### Input File Screen

Choose an input file using the file browser or drag and drop a file onto the drop area. The selected file is shown in the window. Once a file has been selected, choose **Calculate Schedule** to start the scheduling process.

![alt text](docs/ui-design/InputFileScreen.png)

### Solver Progress Screen

While the schedule is being calculated, the application displays a loading screen. The calculation can take some time, depending on the input data and selected solving strategy.

![alt text](docs/ui-design/SolverRunScreen.png)

### Results Screen

After calculation, the results screen reports one of three outcomes:

- The schedule was generated successfully and all requirements were satisfied.
- A schedule was generated with issues. The screen lists the constraints or preferences that could not be fully satisfied.
- No feasible schedule could be generated or errors with parsing the output result in error screen, reporting the issue.

For feasible schedules, you can (usually) choose between exporting the schedule to a file you specified as an input (in excel example it creates a new sheet) or exporting it to a new file - you will be prompted to choose a location and file name.

![alt text](docs/ui-design/ResultsScreen.png)

### Settings

Open **Settings** in the footer to configure the strategies used by the application. The settings panel contains separate tabs for:

- **Input Strategy**: choose how input data is read.
- **Solving Strategy**: choose how the schedule is calculated.
- **Output Strategy**: choose how the generated schedule is exported.

![alt text](docs/ui-design/SettingsSection.png)
### Error Screen

If the calculation fails or the input cannot be processed, the application displays an error screen with a description of the problem.

## Managing Patients and Visits

Structure of the input data differs by the strategy used to read it. 

Currently, the default is `NursePatientBasicReadingStrateg`, which expects an Excel file with this tables in last sheet:
| A | B | C | D | E | F | G | H | I | J | K | L | M |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Id | Name | WeeklyMinutes | Mon | Tue | Wed | Thu | Fri | | Id | Name | TotalMinutes | MinVisits |

## Scheduling Workflow

When app reads the input data, it creates a model of the scheduling problem. Than starts a solver which is trying to find a solution that satisfies as much requirements as possible. You can cancel the solving process at any time, but the solver will not return a partial solution. If the solver finds a solution, you will be able to export it to a file at the next screen. 

## Exporting Data

You will be prompted to choose if you want to export the schedule to the same file as the input one or create a new one. If you choose strategy that exports to different format than the input one, you won't be able to click that button. You need to export it to new file or change a different strategy.

## Configuration

Currently there is no configuration file stored between sessions. It has only 4 options to change - input strategy, solving strategy, output strategy and maximum execution time. 

## Error Messages and Troubleshooting

The application reports input errors for missing files, unsupported formats, invalid or missing IDs/names, invalid time values, malformed rows, invalid availability values, and missing SQLite tables or columns.

Excel files must contain nurse data in columns A-H and patient data in columns J-M. Times must use 30-minute intervals.

The solver may report:
- Patients receiving fewer visits or less care time than required.
- Nurses exceeding their daily working limit.
- Nurses exceeding their weekly working limit.

If no valid schedule can be created, an error message is displayed.

## Data and Privacy

App doesn't store any data between runs and it isn't connected to the internet. All your data is perfectly safe and private.

## Support and Known Limitations

Current version of solver would be hard to change to require pauses for nurses after certain amount of work. (normally 30 minutes after 6 hours of work), this can be solved by using some more clever strategy for solving.

While the application UI can switch languages, the error reporting is done only in 1 language (English), I haven't come up with a good way to include both multiple strategies reporting different errors and multiple languages which are stored inside dedicated resource files.


