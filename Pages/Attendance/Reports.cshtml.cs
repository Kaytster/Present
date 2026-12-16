using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using Present.Models;

namespace Present.Pages.Attendance
{
    public class ReportsModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public ReportsModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty]
        public string StudentScope { get; set; } = "All";

        [BindProperty]
        public string SelectedCourseId { get; set; } = "All";

        [BindProperty]
        public string SelectedModuleId { get; set; } = "All";

        [BindProperty]
        public string SelectedClassId { get; set; } = "All";

        [BindProperty]
        public string SessionType { get; set; } = "All";

        [BindProperty]
        public DateOnly? FromDate { get; set; } = new DateOnly(2026, 9, 1);

        [BindProperty]
        public DateOnly? ToDate { get; set; } = new DateOnly(2026, 11, 11);

        [BindProperty]
        public string FileFormat { get; set; } = "PDF";

        [BindProperty]
        public bool IncludeLateMarks { get; set; } = true;

        [BindProperty]
        public bool IncludeExcusedAbsences { get; set; } = true;

        [BindProperty]
        public bool IncludeStudentIds { get; set; } = false;

        public string? StatusMessage { get; set; }

        public List<SelectListItem> StudentScopeOptions { get; set; } = new();
        public List<SelectListItem> CourseOptions { get; set; } = new();
        public List<SelectListItem> ModuleOptions { get; set; } = new();
        public List<SelectListItem> ClassOptions { get; set; } = new();
        public List<SelectListItem> SessionTypeOptions { get; set; } = new();

        public void OnGet()
        {
            PopulateDropdowns();
        }

        public IActionResult OnPost()
        {
            PopulateDropdowns();

            string scopeText = StudentScope == "All"
                ? "All students"
                : "Specific course / module / class selection";
            string courseText = CourseOptions.FirstOrDefault(x => x.Value == SelectedCourseId)?.Text ?? "All courses";
            string moduleText = ModuleOptions.FirstOrDefault(x => x.Value == SelectedModuleId)?.Text ?? "All modules";
            string classText = ClassOptions.FirstOrDefault(x => x.Value == SelectedClassId)?.Text ?? "All classes";

            StatusMessage =
                $"Generated {FileFormat} report options for {scopeText} | Course: {courseText} | Module: {moduleText} | Class: {classText} | Session: {SessionType} | {FromDate:dd/MM/yyyy} to {ToDate:dd/MM/yyyy}.";

            return Page();
        }

        private void PopulateDropdowns()
        {
            StudentScopeOptions = new List<SelectListItem>
            {
                new("All students", "All"),
                new("Specific selection (Course / Module / Class)", "Specific")
            };

            CourseOptions = new List<SelectListItem> { new("All courses", "All") };
            ModuleOptions = new List<SelectListItem> { new("All modules", "All") };
            ClassOptions = new List<SelectListItem> { new("All classes", "All") };

            SessionTypeOptions = new List<SelectListItem>
            {
                new("All sessions", "All"),
                new("Lecture", "Lecture"),
                new("Lab", "Lab"),
                new("Tutorial", "Tutorial")
            };

            try
            {
                using var connection = _db.OpenConnection();
                LoadModules(connection);
                LoadLookup(connection, "Course", "CourseID", "CourseName", CourseOptions);
                LoadLookup(connection, "Class", "ClassID", "ClassName", ClassOptions);
            }
            catch
            {
                // Keep "All" defaults if a table or column name differs.
            }
        }

        private void LoadModules(SqliteConnection connection)
        {
            if (!TableExists(connection, "Module"))
            {
                return;
            }

            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "ModuleID", "ModuleNumber", "ModuleName"
                FROM "Module"
                ORDER BY "ModuleID";
                """;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (reader.IsDBNull(0)) continue;

                string id = reader.GetValue(0).ToString() ?? string.Empty;
                string number = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                string name = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                string label = string.IsNullOrWhiteSpace(number) ? name : $"{number} {name}".Trim();

                ModuleOptions.Add(new SelectListItem(label, id));
            }
        }

        private static void LoadLookup(
            SqliteConnection connection,
            string tableName,
            string idCol,
            string nameCol,
            List<SelectListItem> target)
        {
            if (!TableExists(connection, tableName))
            {
                return;
            }

            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"""SELECT "{idCol}", "{nameCol}" FROM "{tableName}" ORDER BY "{idCol}";""";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (reader.IsDBNull(0)) continue;

                string id = reader.GetValue(0).ToString() ?? string.Empty;
                string name = reader.IsDBNull(1) ? id : reader.GetString(1);
                target.Add(new SelectListItem(name, id));
            }
        }

        private static bool TableExists(SqliteConnection connection, string tableName)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT 1
                FROM sqlite_master
                WHERE type = 'table' AND name = $name
                LIMIT 1;
                """;
            cmd.Parameters.AddWithValue("$name", tableName);
            return cmd.ExecuteScalar() != null;
        }
    }
}