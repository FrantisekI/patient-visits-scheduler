

## How do we handle issues:

### If there is an issue we can solve without terminating the program

We write it to system diagnostics:

```csh
System.Diagnostics.Debug.WriteLine("Issue report");
```

For example if user doesn't specify in what tab of excel sheet the data we want to read is, 
we read from the last. And only if in that tab is not data in a valid structure, we:


### In case of exception we can't handle:

We use the standard way of throwing exceptions in C#:

```csh
throw new [type]Exception("what went wrong");
```

List of exceptions used in the program should be listed down here, 
but mainly refer to comments in `<exception>` XML doc tags in code:

| Exception type | Location | Description |
| --- | --- | --- |
| `FileNotFoundException` | `ExcelReader.ReadFile`, `ScheduleFileManager.ExportSchedule` | Thrown when the target Excel file path does not exist on disk |
| `InvalidDataException` | `ExcelReader.ReadFile` | Thrown when workbook has no sheets or row/column structure cannot be parsed |
| `IOException` | `ExcelReader.ReadFile`, `ScheduleFileManager.ExportSchedule` | Thrown when file access or write fails (e.g., file locked or permission error) |
