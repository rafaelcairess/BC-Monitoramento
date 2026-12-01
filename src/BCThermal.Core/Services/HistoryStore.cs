using BCThermal.Core.Models;
using Microsoft.Data.Sqlite;

namespace BCThermal.Core.Services;

public sealed class HistoryStore(string filePath, bool simulationDatabase)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _initialized;

    public async Task AppendAsync(HistoryEntry entry, CancellationToken token = default)
    {
        if (entry.IsSimulated != simulationDatabase)
            throw new InvalidOperationException("O tipo de histórico não corresponde ao banco selecionado.");
        await ExecuteAsync(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO readings
                (ts_ms, board1, board2, cpu, fan1_rpm, fan2_rpm, fan3_rpm, fan4_rpm, power_watts, level)
                VALUES ($ts, $board1, $board2, $cpu, $fan1, $fan2, $fan3, $fan4, $power, $level)
                """;
            command.Parameters.AddWithValue("$ts", entry.Timestamp.ToUnixTimeMilliseconds());
            AddNullable(command, "$board1", entry.Board1);
            AddNullable(command, "$board2", entry.Board2);
            AddNullable(command, "$cpu", entry.Cpu);
            AddNullable(command, "$fan1", entry.Fan1Rpm);
            AddNullable(command, "$fan2", entry.Fan2Rpm);
            AddNullable(command, "$fan3", entry.Fan3Rpm);
            AddNullable(command, "$fan4", entry.Fan4Rpm);
            AddNullable(command, "$power", entry.PowerWatts);
            command.Parameters.AddWithValue("$level", (int)entry.Level);
            command.ExecuteNonQuery();
            return 0;
        }, token);
    }

    public Task<IReadOnlyList<HistoryEntry>> QueryAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken token = default) =>
        ExecuteAsync<IReadOnlyList<HistoryEntry>>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT ts_ms, board1, board2, cpu, fan1_rpm, fan2_rpm, fan3_rpm, fan4_rpm, power_watts, level
                FROM readings WHERE ts_ms >= $from AND ts_ms <= $to ORDER BY ts_ms
                """;
            command.Parameters.AddWithValue("$from", from.ToUnixTimeMilliseconds());
            command.Parameters.AddWithValue("$to", to.ToUnixTimeMilliseconds());
            var rows = new List<HistoryEntry>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
                rows.Add(new HistoryEntry(DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(0)),
                    ReadNullable(reader, 1), ReadNullable(reader, 2), ReadNullable(reader, 3),
                    ReadNullable(reader, 4), ReadNullable(reader, 5), ReadNullable(reader, 6),
                    ReadNullable(reader, 7), ReadNullable(reader, 8), (ThermalLevel)reader.GetInt32(9), simulationDatabase));
            return rows;
        }, token);

    public Task<int> PurgeAsync(int retentionDays, DateTimeOffset now, CancellationToken token = default) =>
        ExecuteAsync(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM readings WHERE ts_ms < $cutoff";
            command.Parameters.AddWithValue("$cutoff", now.AddDays(-retentionDays).ToUnixTimeMilliseconds());
            return command.ExecuteNonQuery();
        }, token);

    private async Task<T> ExecuteAsync<T>(Func<SqliteConnection, T> action, CancellationToken token)
    {
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
                {
                    DataSource = filePath,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    Pooling = true,
                    DefaultTimeout = 5
                }.ToString());
                connection.Open();
                if (!_initialized)
                {
                    using var schema = connection.CreateCommand();
                    schema.CommandText = """
                        PRAGMA journal_mode=WAL;
                        CREATE TABLE IF NOT EXISTS readings (
                            id INTEGER PRIMARY KEY,
                            ts_ms INTEGER NOT NULL,
                            board1 REAL, board2 REAL, cpu REAL,
                            fan1_rpm REAL, fan2_rpm REAL, fan3_rpm REAL, fan4_rpm REAL,
                            power_watts REAL, level INTEGER NOT NULL);
                        CREATE INDEX IF NOT EXISTS idx_readings_ts ON readings(ts_ms);
                        """;
                    schema.ExecuteNonQuery();
                    _initialized = true;
                }
                return action(connection);
            }, token).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    private static void AddNullable(SqliteCommand command, string name, double? value) =>
        command.Parameters.AddWithValue(name, value is null ? DBNull.Value : value.Value);

    private static double? ReadNullable(SqliteDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetDouble(ordinal);
}
