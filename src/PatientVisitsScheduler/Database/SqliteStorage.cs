using Microsoft.Data.Sqlite;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Database;

/// <summary>
/// Internal SQLite persistence implementation. Public callers use
/// <see cref="SqliteManager"/>, its loader strategy, and its export strategy.
/// </summary>
internal sealed class SqliteStorage : IScheduleStore
{
    private static readonly IReadOnlyDictionary<string, string[]> RequiredSchema =
        new Dictionary<string, string[]>
        {
            ["nurses"] = ["id", "name", "weekly_available_minutes"],
            ["nurse_availabilities"] = ["id", "nurse_id", "day_of_week"],
            ["patients"] = ["id", "name", "total_required_minutes", "min_visits_count"],
            ["scheduled_visits"] = ["id", "day", "nurse_id", "patient_id", "start_minutes", "duration_minutes"]
        };

    private readonly string _connectionString;

    /// <summary>The SQLite file managed by this instance.</summary>
    public string FilePath { get; }

    public SqliteStorage(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        FilePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath
        }.ToString();
    }

    /// <summary>
    /// Creates the 3NF database schema if it doesn't already exist.
    /// </summary>
    internal void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // 1. nurses: Stores nurse identity and weekly available time
        // 2. nurse_availabilities: 1-to-many table mapping nurse_id to an available workday (0=Mon..4=Fri)
        // 3. patients: Stores patient requirements
        using var command = connection.CreateCommand();
        command.CommandText = @"
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS nurses (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                weekly_available_minutes INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS nurse_availabilities (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nurse_id INTEGER NOT NULL,
                day_of_week INTEGER NOT NULL, -- 0 = Mon, 1 = Tue, ..., 4 = Fri
                FOREIGN KEY (nurse_id) REFERENCES nurses(id) ON DELETE CASCADE,
                UNIQUE(nurse_id, day_of_week)
            );

            CREATE TABLE IF NOT EXISTS patients (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                total_required_minutes INTEGER NOT NULL,
                min_visits_count INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS scheduled_visits (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                day INTEGER NOT NULL,
                nurse_id INTEGER NOT NULL,
                patient_id INTEGER NOT NULL,
                start_minutes INTEGER NOT NULL,
                duration_minutes INTEGER NOT NULL,
                FOREIGN KEY (nurse_id) REFERENCES nurses(id) ON DELETE CASCADE,
                FOREIGN KEY (patient_id) REFERENCES patients(id) ON DELETE CASCADE
            );";

        
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Inserts lists of nurses and patients into SQLite using a single transaction.
    /// </summary>
    internal void SaveData(List<NurseRequirements> nurses, List<PatientRequirements> patients)
    {
        ArgumentNullException.ThrowIfNull(nurses);
        ArgumentNullException.ThrowIfNull(patients);
        ValidateRequirementsForStorage(nurses, patients);

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnableForeignKeys(connection);
        EnsureSchedulerSchema(connection);

        using var transaction = connection.BeginTransaction();

        // A workbook import represents one complete scheduling input. Remove the
        // previous input and its schedule so requirements from separate imports
        // cannot be combined accidentally.
        using (var clearCommand = connection.CreateCommand())
        {
            clearCommand.Transaction = transaction;
            clearCommand.CommandText = @"
                DELETE FROM scheduled_visits;
                DELETE FROM nurse_availabilities;
                DELETE FROM nurses;
                DELETE FROM patients;";
            clearCommand.ExecuteNonQuery();
        }

        // 1. Insert Nurses and their 1:N Availabilities
        using var insertNurseCmd = connection.CreateCommand();
        insertNurseCmd.Transaction = transaction;
        insertNurseCmd.CommandText = @"
            INSERT INTO nurses (id, name, weekly_available_minutes)
            VALUES ($id, $name, $minutes);";

        var pNurseId = insertNurseCmd.Parameters.Add("$id", SqliteType.Integer);
        var pNurseName = insertNurseCmd.Parameters.Add("$name", SqliteType.Text);
        var pNurseMinutes = insertNurseCmd.Parameters.Add("$minutes", SqliteType.Integer);

        using var insertAvailCmd = connection.CreateCommand();
        insertAvailCmd.Transaction = transaction;
        insertAvailCmd.CommandText = @"
            INSERT INTO nurse_availabilities (nurse_id, day_of_week)
            VALUES ($nurseId, $dayOfWeek);";

        var pAvailNurseId = insertAvailCmd.Parameters.Add("$nurseId", SqliteType.Integer);
        var pAvailDay = insertAvailCmd.Parameters.Add("$dayOfWeek", SqliteType.Integer);

        foreach (var nurse in nurses)
        {
            pNurseId.Value = nurse.Id.Value;
            pNurseName.Value = nurse.NurseName;
            pNurseMinutes.Value = nurse.WorkTimePerWeek.TotalMinutes;
            
            insertNurseCmd.ExecuteNonQuery();

            for (int day = 0; day < Math.Min(nurse.AvailableDays.Length, AppData.WorkDaysPerWeek); day++)
            {
                if (nurse.AvailableDays[day])
                {
                    pAvailNurseId.Value = nurse.Id.Value;
                    pAvailDay.Value = day;
                    insertAvailCmd.ExecuteNonQuery();
                }
            }
        }

        // 2. Insert Patients
        using var insertPatientCmd = connection.CreateCommand();
        insertPatientCmd.Transaction = transaction;
        
        insertPatientCmd.CommandText = @"
            INSERT INTO patients (id, name, total_required_minutes, min_visits_count)
            VALUES ($id, $name, $minutes, $min_count);";
        
        var pPatientId = insertPatientCmd.Parameters.Add("$id", SqliteType.Integer);
        var pPatientName = insertPatientCmd.Parameters.Add("$name", SqliteType.Text);
        var pPatientMinutes = insertPatientCmd.Parameters.Add("$minutes", SqliteType.Integer);
        var pPatienMinVisits = insertPatientCmd.Parameters.Add("min_count", SqliteType.Integer);
        
        foreach (var patient in patients)
        {
            pPatientId.Value = patient.Id.Value;
            pPatientName.Value = patient.PatientName;
            pPatientMinutes.Value = patient.MinVisitsTimePerWeek.TotalMinutes;
            pPatienMinVisits.Value = patient.MinVisitsCount;
            
            insertPatientCmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>
    /// Reads nurses and their availabilities from the SQLite database.
    /// </summary>
    internal List<NurseRequirements> LoadNurses()
    {
        var nursesMap = new Dictionary<long, (string Name, int Minutes, bool[] AvailableDays)>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnsureSchedulerSchema(connection);

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT n.id, n.name, n.weekly_available_minutes, a.day_of_week
            FROM nurses n
            LEFT JOIN nurse_availabilities a ON n.id = a.nurse_id
            ORDER BY n.id;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long storedId = reader.GetInt64(0);
            string name = reader.GetString(1).Trim();
            long storedMinutes = reader.GetInt64(2);

            if (storedId < 0 || storedId > int.MaxValue)
            {
                throw new InvalidDataException(
                    $"Nurse ID '{storedId}' must be a non-negative 32-bit integer.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidDataException("Nurse name is required.");
            }

            if (storedMinutes <= 0 || storedMinutes > int.MaxValue ||
                storedMinutes % AppData.TimeQuantile != 0)
            {
                throw new InvalidDataException(
                    $"Weekly available minutes '{storedMinutes}' must be positive and align to the " +
                    $"{AppData.TimeQuantile}-minute quantile.");
            }

            int id = (int)storedId;
            int minutes = (int)storedMinutes;

            if (!nursesMap.TryGetValue(id, out var nurseData))
            {
                nurseData = (name, minutes, new bool[AppData.WorkDaysPerWeek]);
                nursesMap[id] = nurseData;
            }

            if (!reader.IsDBNull(3))
            {
                int day = reader.GetInt32(3);
                if (day < 0 || day >= AppData.WorkDaysPerWeek)
                {
                    throw new InvalidDataException(
                        $"Nurse availability has invalid day '{day}'. " +
                        $"Expected a workday from 0 to {AppData.WorkDaysPerWeek - 1}.");
                }

                nurseData.AvailableDays[day] = true;
            }
        }

        
        return nursesMap
            .Select(kvp => new NurseRequirements(kvp.Value.Name, Time.FromMinutes(kvp.Value.Minutes), kvp.Value.AvailableDays, (int)kvp.Key))
            .ToList();
    }

    /// <summary>
    /// Reads patients from the SQLite database.
    /// </summary>
    internal List<PatientRequirements> LoadPatients()
    {
        var patients = new List<PatientRequirements>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnsureSchedulerSchema(connection);

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT name, total_required_minutes, min_visits_count, id
            FROM patients
            ORDER BY id;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0).Trim();
            long storedMinutes = reader.GetInt64(1);
            long storedVisits = reader.GetInt64(2);
            long storedId = reader.GetInt64(3);

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidDataException("Patient name is required.");
            }

            if (storedMinutes <= 0 || storedMinutes > int.MaxValue ||
                storedMinutes % AppData.TimeQuantile != 0)
            {
                throw new InvalidDataException(
                    $"Total required minutes '{storedMinutes}' must be positive and align to the " +
                    $"{AppData.TimeQuantile}-minute quantile.");
            }

            if (storedVisits <= 0 || storedVisits > int.MaxValue)
            {
                throw new InvalidDataException(
                    $"Minimum visits '{storedVisits}' must be a positive 32-bit integer.");
            }

            if (storedId < 0 || storedId > int.MaxValue)
            {
                throw new InvalidDataException(
                    $"Patient ID '{storedId}' must be a non-negative 32-bit integer.");
            }

            int minutes = (int)storedMinutes;
            int visits = (int)storedVisits;
            int id = (int)storedId;

            if (minutes / AppData.TimeQuantile < visits)
            {
                throw new InvalidDataException(
                    $"Total required minutes '{minutes}' do not provide one {AppData.TimeQuantile}-minute slot " +
                    $"for every minimum visit.");
            }
            
            patients.Add(new PatientRequirements(name, Time.FromMinutes(minutes), visits, id));
        }

        return patients;
    }

    public ScheduleInput ReadInput() => new()
    {
        Nurses = LoadNurses(),
        Patients = LoadPatients()
    };

    /// <summary>
    /// Saves the scheduled visits into the database using a transaction.
    /// </summary>
    internal void SaveSchedule(IEnumerable<ScheduledVisit> visits)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnsureSchedulerSchema(connection);

        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
            VALUES ($day, $nurseId, $patientId, $startMinutes, $durationMinutes);";

        var pDay = command.Parameters.Add("$day", SqliteType.Integer);
        var pNurseId = command.Parameters.Add("$nurseId", SqliteType.Integer);
        var pPatientId = command.Parameters.Add("$patientId", SqliteType.Integer);
        var pStartMinutes = command.Parameters.Add("$startMinutes", SqliteType.Integer);
        var pDurationMinutes = command.Parameters.Add("$durationMinutes", SqliteType.Integer);

        foreach (var visit in visits)
        {
            pDay.Value = visit.Day;
            pNurseId.Value = visit.Nurse.Id.Value;
            pPatientId.Value = visit.Patient.Id.Value;
            pStartMinutes.Value = visit.StartTime.TotalMinutes;
            pDurationMinutes.Value = visit.Duration.TotalMinutes;

            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    internal void SaveSchedule(ScheduleResult schedule) => SaveSchedule(schedule.Visits);

    /// <summary>
    /// Replaces the currently exported schedule with <paramref name="schedule"/>.
    /// This is the SQLite equivalent of overwriting an exported worksheet: repeated
    /// exports do not accumulate stale visits.
    /// </summary>
    public void ReplaceSchedule(ScheduleResult schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        foreach (var visit in schedule.Visits)
        {
            if (GetVisitValidationError(visit.Day, visit.StartTime.TotalMinutes, visit.Duration.TotalMinutes)
                is { } error)
            {
                throw new ArgumentException($"Invalid scheduled visit for export: {error}", nameof(schedule));
            }
        }

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnableForeignKeys(connection);
        EnsureSchedulerSchema(connection);

        using var transaction = connection.BeginTransaction();
        using (var clearCommand = connection.CreateCommand())
        {
            clearCommand.Transaction = transaction;
            clearCommand.CommandText = "DELETE FROM scheduled_visits;";
            clearCommand.ExecuteNonQuery();
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
            VALUES ($day, $nurseId, $patientId, $startMinutes, $durationMinutes);";

        var pDay = command.Parameters.Add("$day", SqliteType.Integer);
        var pNurseId = command.Parameters.Add("$nurseId", SqliteType.Integer);
        var pPatientId = command.Parameters.Add("$patientId", SqliteType.Integer);
        var pStartMinutes = command.Parameters.Add("$startMinutes", SqliteType.Integer);
        var pDurationMinutes = command.Parameters.Add("$durationMinutes", SqliteType.Integer);

        foreach (var visit in schedule.Visits)
        {
            pDay.Value = visit.Day;
            pNurseId.Value = visit.Nurse.Id.Value;
            pPatientId.Value = visit.Patient.Id.Value;
            pStartMinutes.Value = visit.StartTime.TotalMinutes;
            pDurationMinutes.Value = visit.Duration.TotalMinutes;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>
    /// Loads all scheduled visits from the database.
    /// </summary>
    internal List<ScheduledVisit> LoadSchedule()
    {
        var nurses = LoadNurses().ToDictionary(n => n.Id);
        var patients = LoadPatients().ToDictionary(p => p.Id);

        var visits = new List<ScheduledVisit>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        EnsureSchedulerSchema(connection);

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT day, nurse_id, patient_id, start_minutes, duration_minutes
            FROM scheduled_visits
            ORDER BY day, start_minutes;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            int day = reader.GetInt32(0);
            int nurseId = reader.GetInt32(1);
            int patientId = reader.GetInt32(2);
            int startMinutes = reader.GetInt32(3);
            int durationMinutes = reader.GetInt32(4);

            if (GetVisitValidationError(day, startMinutes, durationMinutes) is { } error)
            {
                throw new InvalidDataException($"Stored scheduled visit is invalid: {error}");
            }

            if (!nurses.TryGetValue(nurseId, out var nurse))
            {
                throw new InvalidDataException(
                    $"Scheduled visit references missing nurse ID '{nurseId}'.");
            }

            if (!patients.TryGetValue(patientId, out var patient))
            {
                throw new InvalidDataException(
                    $"Scheduled visit references missing patient ID '{patientId}'.");
            }

            visits.Add(new ScheduledVisit(
                day,
                nurse,
                patient,
                Time.FromMinutes(startMinutes),
                Time.FromMinutes(durationMinutes)
            ));
        }

        return visits;
    }

    private static void EnableForeignKeys(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
    }

    private static void EnsureSchedulerSchema(SqliteConnection connection)
    {
        foreach (var (tableName, requiredColumns) in RequiredSchema)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({tableName});";

            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }

            if (columns.Count == 0)
            {
                throw new InvalidDataException(
                    $"SQLite database is missing the required scheduler schema table '{tableName}'.");
            }

            var missingColumns = requiredColumns.Where(column => !columns.Contains(column)).ToList();
            if (missingColumns.Count > 0)
            {
                throw new InvalidDataException(
                    $"SQLite database has an invalid scheduler schema: table '{tableName}' " +
                    $"is missing column(s) {string.Join(", ", missingColumns)}.");
            }
        }
    }

    private static void ValidateRequirementsForStorage(
        IEnumerable<NurseRequirements> nurses,
        IEnumerable<PatientRequirements> patients)
    {
        var nurseIds = new HashSet<NurseId>();
        foreach (var nurse in nurses)
        {
            ValidateRequirementId(nurse.Id.Value, "Nurse ID");
            ValidateRequirementName(nurse.NurseName, "Nurse name");
            ValidateRequirementMinutes(nurse.WorkTimePerWeek.TotalMinutes, "Weekly available minutes");
            if (!nurseIds.Add(nurse.Id))
            {
                throw new ArgumentException($"Duplicate nurse ID '{nurse.Id}'.", nameof(nurses));
            }
        }

        var patientIds = new HashSet<PatientId>();
        foreach (var patient in patients)
        {
            ValidateRequirementId(patient.Id.Value, "Patient ID");
            ValidateRequirementName(patient.PatientName, "Patient name");
            ValidateRequirementMinutes(patient.MinVisitsTimePerWeek.TotalMinutes, "Total required minutes");
            if (patient.MinVisitsCount <= 0 ||
                patient.MinVisitsTimePerWeek.ToSlot() < patient.MinVisitsCount)
            {
                throw new ArgumentException(
                    "Patient requirements must provide at least one time slot for every minimum visit.",
                    nameof(patients));
            }

            if (!patientIds.Add(patient.Id))
            {
                throw new ArgumentException($"Duplicate patient ID '{patient.Id}'.", nameof(patients));
            }
        }
    }

    private static void ValidateRequirementId(int id, string fieldName)
    {
        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(fieldName, id, $"{fieldName} must be non-negative.");
        }
    }

    private static void ValidateRequirementName(string? name, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }
    }

    private static void ValidateRequirementMinutes(int minutes, string fieldName)
    {
        if (minutes <= 0 || minutes % AppData.TimeQuantile != 0)
        {
            throw new ArgumentException(
                $"{fieldName} must be positive and align to the {AppData.TimeQuantile}-minute quantile.",
                fieldName);
        }
    }

    private static string? GetVisitValidationError(int day, int startMinutes, int durationMinutes)
    {
        if (day < 0 || day >= AppData.WorkDaysPerWeek)
        {
            return $"day '{day}' is outside the workweek (0 to {AppData.WorkDaysPerWeek - 1})";
        }

        if (durationMinutes <= 0)
        {
            return $"duration '{durationMinutes}' minutes is not positive";
        }

        if (startMinutes % AppData.TimeQuantile != 0 ||
            durationMinutes % AppData.TimeQuantile != 0)
        {
            return $"start time and duration must align to the {AppData.TimeQuantile}-minute quantile";
        }

        if (startMinutes < AppData.MinWorkDayStart.TotalMinutes ||
            (long)startMinutes + durationMinutes > AppData.MaxWorkDayEnd.TotalMinutes)
        {
            return $"time range {startMinutes}–{(long)startMinutes + durationMinutes} falls outside the permitted workday";
        }

        return null;
    }
}
