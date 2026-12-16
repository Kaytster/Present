using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;

namespace Present.Pages.Attendance
{
    public class ModulesModel : PageModel
    {
        private readonly PresentDbHelper _db;

        public ModulesModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public string SortBy { get; set; } = "Code";

        public int MinimumAttendancePercent { get; set; } = 80;
        public int TotalSessions { get; set; }
        public List<ModuleCardItem> Modules { get; set; } = new();

        public void OnGet()
        {
            Modules = LoadStudentModules();

            Modules = SortBy switch
            {
                "Name" => Modules.OrderBy(m => m.Name).ToList(),
                "Attendance" => Modules.OrderByDescending(m => m.AttendancePercent).ToList(),
                _ => Modules.OrderBy(m => m.Code).ToList()
            };

            TotalSessions = Modules.Sum(m => m.TotalSessions);
        }

        private List<ModuleCardItem> LoadStudentModules()
        {
            var items = new List<ModuleCardItem>();

            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "ModuleID", "ModuleName", "ModuleNumber", "UniversityID", "CourseID", "AccountID"
                FROM "Module"
                ORDER BY "ModuleID";
                """;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int moduleId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                string moduleName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                string moduleNumber = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);

                items.Add(new ModuleCardItem
                {
                    ModuleId = moduleId,
                    Code = moduleNumber,
                    Name = moduleName,
                    LecturerName = moduleId == 1 ? "Dr. Stuart Minion" : "Dr. Kevin Minion",
                    Room = moduleId == 1 ? "Room 1001" : "Lab 2",
                    NextSessionText = moduleId == 1
                        ? "Tue 11 Nov, 10:00–11:00 (Lecture 9)"
                        : "Thu 13 Nov, 16:00–18:00 (Lab 5)",
                    AttendedSessions = moduleId == 1 ? 8 : 6,
                    TotalSessions = moduleId == 1 ? 9 : 7,
                    IsOnTrack = true,
                    IconGlyph = moduleId == 1 ? "</>" : "?",
                    IconBgColor = moduleId == 1 ? "#b8dfc8" : "#cde97a",
                    IconColor = moduleId == 1 ? "#235c3b" : "#3d5608"
                });
            }

            items.Add(new ModuleCardItem
            {
                ModuleId = 3,
                Code = "M9204SE",
                Name = "Databases",
                LecturerName = "Prof. James Minion",
                Room = "Room 1050",
                NextSessionText = "Tue 11 Nov, 13:00–14:00 (Lab 4)",
                AttendedSessions = 4,
                TotalSessions = 5,
                IsOnTrack = false,
                IconGlyph = "?x",
                IconBgColor = "#cde97a",
                IconColor = "#3d5608"
            });

            return items;
        }

        public class ModuleCardItem
        {
            public int ModuleId { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string LecturerName { get; set; } = string.Empty;
            public string Room { get; set; } = string.Empty;
            public string NextSessionText { get; set; } = string.Empty;
            public int AttendedSessions { get; set; }
            public int TotalSessions { get; set; }
            public bool IsOnTrack { get; set; }
            public string AttendanceNote { get; set; } = string.Empty;
            public string IconGlyph { get; set; } = string.Empty;
            public string IconBgColor { get; set; } = "#e5e7eb";
            public string IconColor { get; set; } = "#111827";

            public int AttendancePercent => TotalSessions > 0
                ? (int)Math.Round((double)AttendedSessions / TotalSessions * 100)
                : 0;
        }
    }
}