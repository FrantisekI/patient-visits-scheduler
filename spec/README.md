# Specification of the final project for relevant C# courses
(When modifying this document, please maintain the layout and structure and follow the inline instructions.)

## C# Courses selection
(Change `[ ]` to `[x]` for the courses you plan to use this final project for.)

- [x] NPRG035 (Programming in C# language | Programování v jazyce C#)
- [ ] NPRG038 (Advanced C# Programming | Pokročilé programování v jazyce C#)
- [ ] NPRG057 (Advanced .NET Programming II | Pokročilé programování pro .NET II)
- [ ] NPRG064 (Programming user interfaces in .NET | Programování uživatelských rozhraní v .NET)


## Specification

### Desktop app for scheduling terrain assistants' shifts

#### Motivation:
A company that helps older or disabled customers by having assistants who go to their homes and help them with their everyday needs. Those assistants also have special needs (shorter shifts, more frequent doctor visits, ...) so the company finds it difficult to schedule shifts for assistants. I want to help with that.

#### Structure:
As an input, there will be an Excel spreadsheet with constraints on customer and employee requirements (length of shifts, breaks, holidays, ...). That data will be converted to an SQLite database. From that database I will create logical constraints for `Google OR tools` that will (hopefully) find a solution which will be converted back to database and create a new `.xlsx` file with the scheduled week. If something goes wrong, it should display a human-readable error in the app.

#### Main Features:
On every run a schedule for 1 week will be generated (or error showed to user)

I know the scheduling problem is really computationally difficult, so I will try to get as accurate schedules as possible.

#### UI/UX:
For a simplistic interface, I chose a Windows 10,11 / Fedora, Gentoo (will probably work on more devices, but I have access only to these to test) desktop app. 
In the base implementation, it will have:

- Select file button (or drag and drop) to specify Excel sheet with predefined structure of what are the customer/employee requirements.

- Calculate schedule button that will try to calculate the schedule.

For good experiance it will have overlay error messages that will tell the user why this schedule can't be computed and possibly suggest a fix. The `CP-SAT` OR tools uses can be run with Assumptions and can return message if they are not satisfied.

#### Persistence:
There is some global configuration set at begining: language preserences, law worker requirements for example that you have to have 30 min brak after 6 hour of work or some company-specific requirements.

The app won't have any memory about previous computations. It will output a schedule each week independently.

It might be a good heuristic to use the previous week as a reference on how to schedule the next one, but currently I'm not planning that.

#### Libraries/Technologies:
- UI framework: `Avalonia.`
- Excel I/O: `ClosedXML`
- SQLite: `Microsoft.Data.Sqlite`
- Solver: `Google.OrTools`

Maybe something for simplifying UI and language settings.



#### Testing:

Since the UI will be really simplistic, I would test that by hand. For the code itself, I will use `xUnit` on CI/CD for unit testing on the GitLab pipeline.

