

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
but mainly refere to comments in <exception> field (these might be outdated):

| Exception type | Location | Description |
| --- | --- | --- |
| ArgumentException | in call of `GetStrategy` | If strategy name is not specified, we can't choose how to write result (we might want to decide to use the most simple one we predefined) |
| IOException | In reading / writing to an excel file (`ExportSchedule`) | If the file user wants to aces nonexistent file or have invalid path |

