using Microsoft.Data.Sqlite;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Database;

public class DatabaseManager
{
    private readonly string _connectionString;

    public DatabaseManager(string databasePath = "scheduler.db")
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath
        }.ToString();
    }

    /// <summary>
    /// Creates the 3NF database schema if it doesn't already exist.
    /// </summary>
    public void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // 1. nurses: Stores nurse identity and weekly available time
        // 2. nurse_availabilities: 1-to-many table mapping nurse_id to available day_of_week (0=Mon..6=Sun)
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
                day_of_week INTEGER NOT NULL, -- 0 = Mon, 1 = Tue, ..., 6 = Sun
                FOREIGN KEY (nurse_id) REFERENCES nurses(id) ON DELETE CASCADE,
                UNIQUE(nurse_id, day_of_week)
            );

            CREATE TABLE IF NOT EXISTS patients (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                total_required_minutes INTEGER NOT NULL,
                min_visits_count INTEGER NOT NULL
            );";

        
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Inserts lists of nurses and patients into SQLite using a single transaction.
    /// </summary>
    public void SaveData(List<NurseRequirements> nurses, List<PatientRequirements> patients)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var transaction = connection.BeginTransaction();

        // 1. Insert Nurses and their 1:N Availabilities
        using var insertNurseCmd = connection.CreateCommand();
        insertNurseCmd.Transaction = transaction;
        insertNurseCmd.CommandText = @"
            INSERT INTO nurses (name, weekly_available_minutes)
            VALUES ($name, $minutes);
            SELECT last_insert_rowid();"; // Returns the newly generated nurse id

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
            pNurseName.Value = nurse.NurseName;
            pNurseMinutes.Value = nurse.WorkTimePerWeek;
            
            // ExecuteScalar retrieves the id from `last_insert_rowid()`
            long nurseId = (long)insertNurseCmd.ExecuteScalar()!;

            for (int day = 0; day < nurse.AvailableDays.Length; day++)
            {
                if (nurse.AvailableDays[day])
                {
                    pAvailNurseId.Value = nurseId;
                    pAvailDay.Value = day;
                    insertAvailCmd.ExecuteNonQuery();
                }
            }
        }

        // 2. Insert Patients
        using var insertPatientCmd = connection.CreateCommand();
        insertPatientCmd.Transaction = transaction;
        
        insertPatientCmd.CommandText = @"
            INSERT INTO patients (name, total_required_minutes, min_visits_count)
            VALUES ($name, $minutes, $min_count);";
        
        var pPatientName = insertPatientCmd.Parameters.Add("$name", SqliteType.Text);
        var pPatientMinutes = insertPatientCmd.Parameters.Add("$minutes", SqliteType.Integer);
        var pPatienMinVisits = insertPatientCmd.Parameters.Add("min_count", SqliteType.Integer);
        
        foreach (var patient in patients)
        {
            pPatientName.Value = patient.PatientName;
            pPatientMinutes.Value = patient.MinVisitsTimePerWeek;
            pPatienMinVisits.Value = patient.MinVisitsCount;
            
            insertPatientCmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>
    /// Reads nurses and their availabilities from the SQLite database.
    /// </summary>
    public List<NurseRequirements> LoadNurses()
    {
        var nursesMap = new Dictionary<long, (string Name, int Minutes, bool[] AvailableDays)>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT n.id, n.name, n.weekly_available_minutes, a.day_of_week
            FROM nurses n
            LEFT JOIN nurse_availabilities a ON n.id = a.nurse_id
            ORDER BY n.id;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long id = reader.GetInt64(0);
            string name = reader.GetString(1);
            int minutes = reader.GetInt32(2);

            if (!nursesMap.TryGetValue(id, out var nurseData))
            {
                nurseData = (name, minutes, new bool[7]);
                nursesMap[id] = nurseData;
            }

            if (!reader.IsDBNull(3))
            {
                int day = reader.GetInt32(3);
                if (day >= 0 && day < 7)
                {
                    nurseData.AvailableDays[day] = true;
                }
            }
        }

        
        return nursesMap.Values
            .Select(n => new NurseRequirements(n.Name, Time.FromMinutes(n.Minutes), n.AvailableDays))
            .ToList();
    }

    /// <summary>
    /// Reads patients from the SQLite database.
    /// </summary>
    public List<PatientRequirements> LoadPatients()
    {
        var patients = new List<PatientRequirements>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT name, total_required_minutes, min_visits_count, id
            FROM patients
            ORDER BY id;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0);
            int minutes = reader.GetInt32(1);
            Time patiTime = Time.FromMinutes(minutes);
            int visits = reader.GetInt32(2);
            int id = reader.GetInt32(3);
            
            patients.Add(new PatientRequirements(name, patiTime, visits, id));
        }

        return patients;
    }
}
