using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace Present.Pages.Dashboard
{
    public class StudentDashModel : PageModel
    {
        private readonly string _connectionString;

        public StudentDashModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("PresentDb")
                ?? throw new InvalidOperationException("Missing connection string.");
        }

        public List<AttendanceRow> Logs { get; } = [];

        public void OnGet()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var pragmaCmd = connection.CreateCommand();
            pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
            pragmaCmd.ExecuteNonQuery();

            using var cmd = connection.CreateCommand();
            cmd.CommandText = """ 
                    SELECT
                        al."LogID",
                        u."FirstName" || ' ' || u."LastName" AS StudentName,
                        al."TimeLogged",
                        al."Type",
                        al."ModuleID",
                        al."ClassID"
                    FROM "AttendanceLog" al
                    INNER JOIN "User" u ON al."AccountID" = u."AccountID"
                    ORDER BY al."TimeLogged" DESC, al."LogID" DESC;
                    """;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Logs.Add(new AttendanceRow(
                    LogId: reader.GetInt32(0),
                    StudentName: reader.GetString(1),
                    TimeLogged: reader.GetString(2),
                    Type: reader.GetString(3),
                    ModuleId: reader.GetInt32(4),
                    ClassId: reader.GetInt32(5)
                ));
            }
        }

        public record AttendanceRow(
            int LogId,
            string StudentName,
            string TimeLogged,
            string Type,
            int ModuleId,
            int ClassId
            );
    }
}
