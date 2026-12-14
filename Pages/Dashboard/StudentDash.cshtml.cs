using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Present.Models;

namespace Present.Pages.Dashboard
{
    public class StudentDashModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public StudentDashModel(PresentDbHelper db)
        {
            _db = db;
        }

        public int AttendanceRate { get; set; }
        public int SessionsAttended { get; set; }
        public int TotalSessions { get; set; }
        public int LateCount { get; set; }
        public int ExcusedCount { get; set; }

        public string ActiveAlertSession { get; set; } = string.Empty;

        public int AccountId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string UniEmail { get; set; } = string.Empty;
        public List<SessionItem> TodaysSessions { get; set; } = new();
        public List<SessionItem> UpcomingSessions { get; set; } = new();
        public List<SessionItem> RecentSessions { get; set; } = new();
        public List<ModuleAttendanceItem> ModuleBreakdown { get; set; } = new();
        public List<AttendanceRow> Logs { get; set; } = new();

        public IActionResult OnGet()
        {
            int? sessionAccountId = HttpContext.Session.GetInt32("AccountID");
            if (!sessionAccountId.HasValue)
            {
                return RedirectToPage("/Login/Username");
            }

            AccountId = sessionAccountId.Value;

            using var connection = _db.OpenConnection();

            using (var userCmd = connection.CreateCommand())
            {
                userCmd.CommandText = """
                    SELECT "UserID", "FirstName", "LastName", "UniEmail"
                    FROM "User"
                    WHERE "AccountID" = $accountId
                    LIMIT 1
                    """;
                userCmd.Parameters.AddWithValue("$accountId", AccountId);

                using var reader = userCmd.ExecuteReader();
                if (!reader.Read())
                {
                    HttpContext.Session.Remove("AccountID");
                    return RedirectToPage("/Login/Username");
                }

                FirstName = reader.GetString(0);
                LastName = reader.GetString(1);
                //UserId = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                //FirstName = reader.GetString(1);
                //LastName = reader.GetString(2);
                //UniEmail = reader.GetString(3);
            }

            //using (var attendCmd = connection.CreateCommand())
            //{
            //    attendCmd.CommandText = """
            //        SELECT "SessionDate", "Status"
            //        FROM "AttendanceLog"
            //        WHERE "AccountID" = $accountId
            //        ORDER BY "SessionDate" DESC;
            //        """;
            //    attendCmd.Parameters.AddWithValue("$accountId", AccountId);

            //    using var attendReader = attendCmd.ExecuteReader();
            //    while (attendReader.Read())
            //    {
            //        Logs.Add(new AttendanceRow
            //        {
            //            SessionDate = attendReader.IsDBNull(0) ? string.Empty : attendReader.GetString(0),
            //            Status = attendReader.IsDBNull(1) ? string.Empty : attendReader.GetString(1)
            //        });
            //    }


            using (var recentCmd = connection.CreateCommand())
            {
                recentCmd.CommandText = """
                    SELECT "TimeLogged", "Type", "ModuleID", "ClassID"
                    FROM "AttendanceLog"
                    WHERE "AccountID" = $accountId
                    ORDER BY "LogID" DESC;
                    """;
                recentCmd.Parameters.AddWithValue("$accountId", AccountId);

                using var recentReader = recentCmd.ExecuteReader();
                while (recentReader.Read())
                {
                    string timeLogged = recentReader.IsDBNull(0) ? string.Empty : recentReader.GetString(0);
                    string type = recentReader.IsDBNull(1) ? string.Empty : recentReader.GetString(1);
                    string moduleId = recentReader.IsDBNull(2) ? string.Empty : recentReader.GetValue(2).ToString() ?? string.Empty;
                    string classId = recentReader.IsDBNull(3) ? string.Empty : recentReader.GetValue(3).ToString() ?? string.Empty;

                    RecentSessions.Add(new SessionItem
                    {
                        Module = $"Module {moduleId}",
                        LectureNo = $"Class {classId}",
                        Start = timeLogged,
                        Status = type
                    });
                }
            }

            SessionsAttended = RecentSessions.Count;

            using (var classCountCmd = connection.CreateCommand())
            {
                classCountCmd.CommandText = """
                    SELECT COUNT(*)
                    FROM "Class";
                    """;
                TotalSessions = Convert.ToInt32(classCountCmd.ExecuteScalar() ?? 0);
            }

            AttendanceRate = TotalSessions > 0
                ? (int)Math.Round((double)SessionsAttended / TotalSessions * 100)
                : 0;

            LateCount = RecentSessions.Count(s => s.Status.Equals("Late", StringComparison.OrdinalIgnoreCase));
            ExcusedCount = RecentSessions.Count(s => s.Status.Equals("Excused", StringComparison.OrdinalIgnoreCase));

            string moduleName = "Module 1";
            using (var modCmd = connection.CreateCommand())
            {
                modCmd.CommandText = """
                    SELECT "ModuleName"
                    FROM "Module"
                    WHERE "ModuleID" = 1
                    LIMIT 1;
                    """;
                var modResult = modCmd.ExecuteScalar();
                if (modResult != null && modResult != DBNull.Value)
                {
                    moduleName = modResult.ToString() ?? "Module 1";
                }
            }

            ModuleBreakdown.Clear();
            ModuleBreakdown.Add(new ModuleAttendanceItem
            {
                ModuleName = moduleName,
                Attended = SessionsAttended,
                Total = TotalSessions,
                Percentage = AttendanceRate
            });


            return Page();
        }

        public class SessionItem
        {
            public string Start { get; set; } = string.Empty;
            public string Finish { get; set; } = string.Empty;
            public string Module { get; set; } = string.Empty;
            public string LectureNo { get; set; } = string.Empty;
            public string RoomNo { get; set; } = string.Empty;
            public string StaffName { get; set; } = string.Empty;
            public string CheckedInTime { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string DaysAwayLabel { get; set; } = string.Empty;
        }

        public class ModuleAttendanceItem
        {
            public string ModuleName { get; set; } = string.Empty;
            public int Percentage { get; set; }
            public int Attended { get; set; }
            public int Total { get; set; }
        }
    }


    public class AttendanceRow
        {
            public string SessionDate { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string StudentName { get; set; } = string.Empty;
            public string TimeLogged { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string ModuleId { get; set; } = string.Empty;
            public string ClassId { get; set; } = string.Empty;
        } 



        //private readonly string _connectionString;

        //public StudentDashModel(IConfiguration configuration)
        //{
        //    _connectionString = configuration.GetConnectionString("PresentDb")
        //        ?? throw new InvalidOperationException("Missing connection string.");
        //}

        //public List<AttendanceRow> Logs { get; } = [];

        //public void OnGet()
        //{
        //    using var connection = new SqliteConnection(_connectionString);
        //    connection.Open();

        //    using var pragmaCmd = connection.CreateCommand();
        //    pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
        //    pragmaCmd.ExecuteNonQuery();

        //    using var cmd = connection.CreateCommand();
        //    cmd.CommandText = """ 
        //            SELECT
        //                al."LogID",
        //                u."FirstName" || ' ' || u."LastName" AS StudentName,
        //                al."TimeLogged",
        //                al."Type",
        //                al."ModuleID",
        //                al."ClassID"
        //            FROM "AttendanceLog" al
        //            INNER JOIN "User" u ON al."AccountID" = u."AccountID"
        //            ORDER BY al."TimeLogged" DESC, al."LogID" DESC;
        //            """;

        //    using var reader = cmd.ExecuteReader();
        //    while (reader.Read())
        //    {
        //        Logs.Add(new AttendanceRow(
        //            LogId: reader.GetInt32(0),
        //            StudentName: reader.GetString(1),
        //            TimeLogged: reader.GetString(2),
        //            Type: reader.GetString(3),
        //            ModuleId: reader.GetInt32(4),
        //            ClassId: reader.GetInt32(5)
        //        ));
        //    }
        //}

        //public record AttendanceRow(
        //    int LogId,
        //    string StudentName,
        //    string TimeLogged,
        //    string Type,
        //    int ModuleId,
        //    int ClassId
        //    );
    }

