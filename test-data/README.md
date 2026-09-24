# Manual frontend fixtures

These files are for exercising the desktop frontend by hand. They use the
same workbook and SQLite formats as the application.

- `valid-requirements.xlsx`
  - Choose **Nurse Patient Basic Reading** and the basic solver.
  - Expected: a feasible schedule with no issues. Exporting back to this file
    creates a new worksheet.

- `invalid-availability.xlsx`
  - Choose **Nurse Patient Basic Reading**.
  - Expected: the error screen reports the unsupported availability value
    `maybe` in cell `D2`.

- `suboptimal-requirements.xlsx`
  - One nurse is available only on Monday; one patient requests six visits.
  - Expected: a schedule with patient shortfall issues rather than a parser
    error.

- `large-near-feasible-requirements.xlsx`
  - 20 nurses and 70 patients, representing 140 one-hour visits.
  - Expected: all patient visits are scheduled; the total weekly nurse capacity
    is deliberately short by 30 minutes, so the result contains one nurse
    weekly-overcapacity issue. This is useful for the loading, cancellation,
    and results screens.

- `valid-requirements.sqlite`
  - Choose **SQLite schedule input** and **SQLite scheduled visits**.
  - Expected: a feasible schedule; exporting to the source database writes its
    first schedule. Copy the file first if you want to preserve the fixture's
    empty `scheduled_visits` table.

- `existing-schedule.sqlite`
  - Has the same valid requirements plus two previously exported visits.
  - Choose the SQLite input/output strategies and export a new result.
  - Expected: the old visits are replaced, not accumulated.

- `invalid-schema.sqlite`
  - A valid SQLite file, but not a scheduler database.
  - Choose **SQLite schedule input**.
  - Expected: the error screen reports a missing scheduler-schema table.

`suboptimal-schedule.xlsx` predates this set and remains available as an
additional sample workbook.
