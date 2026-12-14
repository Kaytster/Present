using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;


namespace Present.Pages.Dashboard
{
    public class StaffDashModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public StaffDashModel(PresentDbHelper db)
        {
            _db = db;
        }

        public int AccountId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public int AttendanceRate { get; set; }
        public int StudentsEnrolled { get; set; }
        public int StudentsBelow80 { get; set; }
        public int ReportsThisMonth { get; set; }

        public List<RecentCheckinItem> RecentCheckins { get; set; } = new();
        public List<ModuleAttendanceItem> ModuleBreakdown { get; set; } = new();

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
                    SELECT "FirstName", "LastName"
                    FROM "User"
                    WHERE "AccountID" = $accountId
                    LIMIT 1;
                    """;
                userCmd.Parameters.AddWithValue("$accountId", AccountId);

                using var reader = userCmd.ExecuteReader();
                if (!reader.Read())
                {
                    HttpContext.Session.Remove("AccountID");
                    return RedirectToPage("/Login/Username");
                }

                FirstName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                LastName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            }

            using (var enrolledCmd = connection.CreateCommand())
            {
                enrolledCmd.CommandText = """
                    SELECT COUNT(*)
                    FROM "User" u
                    WHERE NOT EXISTS (
                        SELECT 1 FROM "UserRole" ur WHERE ur."AccountID" = u."AccountID"
                    );
                    """;
                StudentsEnrolled = Convert.ToInt32(enrolledCmd.ExecuteScalar() ?? 0);
            }

            int totalClasses = 0;
            using (var classCmd = connection.CreateCommand())
            {
                classCmd.CommandText = """SELECT COUNT(*) FROM "Class";""";
                totalClasses = Convert.ToInt32(classCmd.ExecuteScalar() ?? 0);
            }

            int totalCheckins = 0;
            using (var logCountCmd = connection.CreateCommand())
            {
                logCountCmd.CommandText = """
                    SELECT COUNT(*)
                    FROM "AttendanceLog"
                    WHERE LOWER("Type") = 'student' OR "Type" IS NULL;
                    """;
                totalCheckins = Convert.ToInt32(logCountCmd.ExecuteScalar() ?? 0);
            }

            int expectedCheckins = StudentsEnrolled * totalClasses;
            AttendanceRate = expectedCheckins > 0
                ? Math.Clamp((int)Math.Round((double)totalCheckins / expectedCheckins * 100), 0, 100)
                : 0;

            if (StudentsEnrolled > 0 && totalClasses > 0)
            {
                using var belowCmd = connection.CreateCommand();
                belowCmd.CommandText = """
                    SELECT COUNT(*)
                    FROM "User" u
                    WHERE NOT EXISTS (
                        SELECT 1 FROM "UserRole" ur WHERE ur."AccountID" = u."AccountID"
                    )
                    AND (
                        CAST((
                            SELECT COUNT(*)
                            FROM "AttendanceLog" al
                            WHERE al."AccountID" = u."AccountID"
                        ) AS REAL) / $totalClasses
                    ) < 0.80;
                    """;
                belowCmd.Parameters.AddWithValue("$totalClasses", totalClasses);
                StudentsBelow80 = Convert.ToInt32(belowCmd.ExecuteScalar() ?? 0);
            }

            using (var checkinsCmd = connection.CreateCommand())
            {
                checkinsCmd.CommandText = """
                    SELECT
                        al."LogID",
                        COALESCE(u."FirstName" || ' ' || u."LastName", 'Student ' || al."AccountID") AS StudentName,
                        COALESCE(m."ModuleName", 'Module ' || al."ModuleID") AS ModuleName,
                        COALESCE(al."Type", 'Present') AS Status
                    FROM "AttendanceLog" al
                    LEFT JOIN "User" u ON al."AccountID" = u."AccountID"
                    LEFT JOIN "Module" m ON al."ModuleID" = m."ModuleID"
                    ORDER BY al."LogID" DESC
                    LIMIT 10;
                    """;

                using var checkinsReader = checkinsCmd.ExecuteReader();
                while (checkinsReader.Read())
                {
                    int logId = checkinsReader.IsDBNull(0) ? 0 : checkinsReader.GetInt32(0);
                    string studentName = checkinsReader.IsDBNull(1) ? string.Empty : checkinsReader.GetString(1);
                    string moduleName = checkinsReader.IsDBNull(2) ? string.Empty : checkinsReader.GetString(2);
                    string rawStatus = checkinsReader.IsDBNull(3) ? "Present" : checkinsReader.GetString(3);

                    // Map log Type (e.g. "Student" / "Late") to badge label shown in image_aff642.png
                    string statusLabel = rawStatus.Equals("Late", StringComparison.OrdinalIgnoreCase)
                        ? "Late"
                        : "Present";

                    RecentCheckins.Add(new RecentCheckinItem
                    {
                        LogId = logId,
                        StudentName = studentName,
                        ModuleName = moduleName,
                        Status = statusLabel
                    });
                }
            }

            string firstModuleName = "Module 1";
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
                    firstModuleName = modResult.ToString() ?? "Module 1";
                }
            }

            ModuleBreakdown.Clear();
            ModuleBreakdown.Add(new ModuleAttendanceItem
            {
                ModuleName = firstModuleName,
                Attended = totalCheckins,
                Total = expectedCheckins,
                Percentage = AttendanceRate
            });

            return Page();
        }

        public class RecentCheckinItem
        {
            public int LogId { get; set; }
            public string StudentName { get; set; } = string.Empty;
            public string ModuleName { get; set; } = string.Empty;
            public string Status { get; set; } = "Present";
        }

        public class ModuleAttendanceItem
        {
            public string ModuleName { get; set; } = string.Empty;
            public int Percentage { get; set; }
            public int Attended { get; set; }
            public int Total { get; set; }
        }
    }
}
        