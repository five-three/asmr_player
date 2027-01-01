using Microsoft.Data.Sqlite;

namespace Asmr;

public class Store
{
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "asmr_player");
    readonly string file;
    public Store(string? path = null)
    {
        Directory.CreateDirectory(path ?? Dir);
        file = new SqliteConnectionStringBuilder { DataSource = Path.Combine(path ?? Dir, "player.db"), Pooling = false }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS snapshot (key TEXT PRIMARY KEY, value TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS durations (name TEXT PRIMARY KEY, stamp INTEGER, seconds REAL);
            """;
        cmd.ExecuteNonQuery();
    }
    public SqliteConnection Open()
    {
        var db = new SqliteConnection(file);
        db.Open();
        return db;
    }
    public T Read<T>(string key) where T : new()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT value FROM snapshot WHERE key=$key";
        cmd.Parameters.AddWithValue("$key", key);
        return cmd.ExecuteScalar() is string s ? JsonSerializer.Deserialize<T>(s) ?? new() : new();
    }
    public void Save<T>(string key, T value)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO snapshot(key,value) VALUES($key,$value)";
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$value", JsonSerializer.Serialize(value));
        cmd.ExecuteNonQuery();
    }
}
