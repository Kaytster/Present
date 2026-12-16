using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;

namespace Present.Pages.Attendance
{
    public class CheckInModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public CheckInModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty]
        public string[] Code { get; set; } = Array.Empty<string>();

        public string? ErrorMessage { get; set; }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            string enteredCode = string.Concat(Code ?? Array.Empty<string>()).Trim();

            if (enteredCode.Length != 6)
            {
                ErrorMessage = "Please enter all 6 digits of the check-in code.";
                return Page();
            }

            int classId = 4;
            int moduleId = 1;
            int courseId = 1;
            int studentId = HttpContext.Session.GetInt32("AccountID") ?? 0;

            if (studentId == 0)
            {
                ErrorMessage = "You must be signed in as a student to check in.";
                return Page();
            }

            using var connection = _db.OpenConnection();

            int codeId;
            string dbCode;
            string status;

            using (var selectCmd = connection.CreateCommand())
            {
                selectCmd.CommandText = """
                    SELECT "CodeID", "CodeValue", "Status"
                    FROM "CodeLog"
                    WHERE "ClassID" = $classId
                    LIMIT 1;
                    """;
                selectCmd.Parameters.AddWithValue("$classId", classId);

                using var reader = selectCmd.ExecuteReader();
                if (!reader.Read())
                {
                    ErrorMessage = "No active check-in code found for this class.";
                    return Page();
                }

                codeId = reader.GetInt32(0);
                dbCode = reader.GetString(1).Trim();
                status = reader.GetString(2).Trim();
            }

            if (!string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase))
            {
                ErrorMessage = "This check-in code is no longer open.";
                return Page();
            }

            if (enteredCode != dbCode)
            {
                ErrorMessage = "Invalid check-in code. Please try again.";
                return Page();
            }

            int userId = HttpContext.Session.GetInt32("UserID") ?? 0;

            if (userId == 0)
            {
                using var userCmd = connection.CreateCommand();
                userCmd.CommandText = """
                    SELECT "UserID"
                    FROM "User"
                    WHERE "AccountID" = $accountId
                    LIMIT 1;
                    """;
                userCmd.Parameters.AddWithValue("$accountId", studentId);

                object? userResult = userCmd.ExecuteScalar();
                if (userResult != null && userResult != DBNull.Value)
                {
                    userId = Convert.ToInt32(userResult);
                }
            }

            using var insertAttendanceCmd = connection.CreateCommand();
            insertAttendanceCmd.CommandText = """
                INSERT INTO "AttendanceLog" ("TimeLogged", "AccountID", "UserID", "ModuleID", "CourseID", "Type", "ClassID")
                VALUES ($timeLogged, $accountId, $userId, $moduleId, $courseId, $type, $classId);
                """;
            insertAttendanceCmd.Parameters.AddWithValue("$timeLogged", DateTimeOffset.UtcNow.ToString("HH:mm:ss"));
            insertAttendanceCmd.Parameters.AddWithValue("$accountId", studentId);
            insertAttendanceCmd.Parameters.AddWithValue("$userId", userId == 0 ? DBNull.Value : userId);
            insertAttendanceCmd.Parameters.AddWithValue("$moduleId", moduleId);
            insertAttendanceCmd.Parameters.AddWithValue("$courseId", courseId);
            insertAttendanceCmd.Parameters.AddWithValue("$type", "Student");
            insertAttendanceCmd.Parameters.AddWithValue("$classId", classId);
            insertAttendanceCmd.ExecuteNonQuery();

            return RedirectToPage("/Dashboard/StudentDash");
        }
    }
}