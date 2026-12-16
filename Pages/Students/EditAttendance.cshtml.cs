using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;

namespace Present.Pages.Students
{
    public class EditAttendanceModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public EditAttendanceModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty]
        public int LogId { get; set; }

        [BindProperty]
        public string SelectedStatus { get; set; } = string.Empty;

        [BindProperty]
        public string CheckedInAt { get; set; } = string.Empty;

        [BindProperty]
        public string? ReasonForChange { get; set; }

        public string StudentName { get; set; } = string.Empty;
        public string StudentNumber { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string OriginalTimestamp { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public void OnGet(int logId)
        {
            LogId = logId;
            LoadAttendanceDetails(logId, populateCheckedInAt: true);
        }

        public IActionResult OnPost()
        {
            if (LogId <= 0)
            {
                ErrorMessage = "Invalid attendance log ID.";
                return Page();
            }

            string updatedTime = string.IsNullOrWhiteSpace(CheckedInAt)
                ? DateTime.Now.ToString("HH:mm:ss")
                : CheckedInAt.Trim();

            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                UPDATE "AttendanceLog"
                SET "TimeLogged" = $timeLogged,
                    "Type" = 'Update'
                WHERE "LogID" = $logId;
                """;
            cmd.Parameters.AddWithValue("$timeLogged", updatedTime);
            cmd.Parameters.AddWithValue("$logId", LogId);

            int rowsAffected = cmd.ExecuteNonQuery();
            if (rowsAffected == 0)
            {
                ErrorMessage = "Attendance record was not found.";
                LoadAttendanceDetails(LogId, populateCheckedInAt: false);
                return Page();
            }

            return RedirectToPage("/Dashboard/StaffDash");
        }

        private void LoadAttendanceDetails(int logId, bool populateCheckedInAt)
        {
            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "TimeLogged", "AccountID", "UserID", "ModuleID", "CourseID", "ClassID"
                FROM "AttendanceLog"
                WHERE "LogID" = $logId
                LIMIT 1;
                """;
            cmd.Parameters.AddWithValue("$logId", logId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                string timeLogged = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                OriginalTimestamp = timeLogged;

                if (populateCheckedInAt && string.IsNullOrWhiteSpace(CheckedInAt))
                {
                    CheckedInAt = timeLogged;
                }

                int accountId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                int userId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                int moduleId = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                int classId = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);

                StudentNumber = userId > 0 ? userId.ToString() : (accountId > 0 ? accountId.ToString() : string.Empty);
                ModuleName = moduleId > 0 ? $"Module {moduleId}" : string.Empty;
                ClassName = classId > 0 ? $"Class {classId}" : string.Empty;
                StudentName = accountId > 0 ? $"Account #{accountId}" : "Student";
            }
        }
    }
}