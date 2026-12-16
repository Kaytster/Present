using Microsoft.Data.Sqlite;

namespace Present.Models;

public class PresentDbHelper
{
    private readonly string _connectionString;

    public PresentDbHelper(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("PresentDb")
            ?? throw new InvalidOperationException("Missing connection string");
    }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = """
            PRAGMA foreign_keys = ON;
            PRAGMA busy_timeout = 5000;
            """;
        pragmaCmd.ExecuteNonQuery();
        return connection;
    }
}

