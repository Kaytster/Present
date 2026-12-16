using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;

namespace Present.Pages.Students
{
    public class StudentListModel : PageModel
    {
        private readonly PresentDbHelper _db;
        private const int PageSize = 5;

        public StudentListModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public string AttendanceFilter { get; set; } = "All";

        [BindProperty(SupportsGet = true)]
        public int PageNumber { get; set; } = 1;

        public string AcademicYear { get; set; } = "2026/27";
        public int MinimumAttendancePercent { get; set; } = 80;

        public int TotalStudentsCount { get; set; }
        public int AverageAttendancePercent { get; set; }
        public int BelowMinimumCount { get; set; }
        public int FilteredStudentsCount { get; set; }

        public List<StudentRow> PagedStudents { get; set; } = new();
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber * PageSize < FilteredStudentsCount;

        public void OnGet()
        {
            if (PageNumber < 1)
            {
                PageNumber = 1;
            }

            var allStudents = LoadAdvisorStudents();

            TotalStudentsCount = allStudents.Count;
            AverageAttendancePercent = allStudents.Count > 0
                ? (int)Math.Round(allStudents.Average(s => s.AttendancePercent))
                : 0;
            BelowMinimumCount = allStudents.Count(s => s.AttendancePercent < MinimumAttendancePercent);

            var filtered = allStudents
                .OrderBy(s => s.AttendancePercent >= MinimumAttendancePercent)
                .ThenBy(s => s.AttendancePercent)
                .ThenBy(s => s.FullName)
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                string term = SearchTerm.Trim();
                filtered = filtered.Where(s =>
                    s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    s.StudentNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    s.ProgrammeName.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (AttendanceFilter == "Below")
            {
                filtered = filtered.Where(s => s.AttendancePercent < MinimumAttendancePercent);
            }
            else if (AttendanceFilter == "OnTrack")
            {
                filtered = filtered.Where(s => s.AttendancePercent >= MinimumAttendancePercent);
            }

            var filteredList = filtered.ToList();
            FilteredStudentsCount = filteredList.Count;

            PagedStudents = filteredList
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
        }

        private List<StudentRow> LoadAdvisorStudents()
        {
            var students = new List<StudentRow>();

            var dbDefaults = new[]
            {
                new { Programme = "Software Engineering", Attended = 14, Total = 19, LastCheckIn = "Tue 11 Nov, 10:14" },
                new { Programme = "Software Engineering", Attended = 15, Total = 18, LastCheckIn = "Mon 10 Nov, 13:05" }
            };

            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "AccountID", "UserID", "FirstName", "LastName"
                FROM "User"
                ORDER BY "AccountID"
                LIMIT 2;
                """;

            using var reader = cmd.ExecuteReader();
            int index = 0;
            while (reader.Read() && index < 2)
            {
                var defaults = dbDefaults[index];
                int accountId = reader.IsDBNull(0) ? index + 1 : reader.GetInt32(0);
                string userId = reader.IsDBNull(1) ? string.Empty : reader.GetValue(1).ToString() ?? string.Empty;
                string firstName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                string lastName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
                string fullName = $"{firstName} {lastName}".Trim();

                students.Add(new StudentRow
                {
                    LatestLogId = accountId,
                    FullName = string.IsNullOrWhiteSpace(fullName) ? $"Student {index + 1}" : fullName,
                    StudentNumber = userId,
                    ProgrammeName = defaults.Programme,
                    AttendedSessions = defaults.Attended,
                    TotalSessions = defaults.Total,
                    LastCheckInText = defaults.LastCheckIn
                });

                index++;
            }

            for (int i = students.Count; i < 2; i++)
            {
                var defaults = dbDefaults[i];
                students.Add(new StudentRow
                {
                    LatestLogId = i + 1,
                    FullName = $"Student {i + 1}",
                    StudentNumber = $"0000000{i + 1}",
                    ProgrammeName = defaults.Programme,
                    AttendedSessions = defaults.Attended,
                    TotalSessions = defaults.Total,
                    LastCheckInText = defaults.LastCheckIn
                });
            }

            students.AddRange(GetHardcodedStudents());

            return students.Take(5).ToList();
        }

        private static List<StudentRow> GetHardcodedStudents()
        {
            return new List<StudentRow>
            {
                new() { LatestLogId = 3, FullName = "Sofia Mendes", StudentNumber = "78490491", ProgrammeName = "Software Engineering", AttendedSessions = 13, TotalSessions = 16, LastCheckInText = "Tue 11 Nov, 10:01" },
                new() { LatestLogId = 4, FullName = "Ben Carter", StudentNumber = "13350089", ProgrammeName = "Software Engineering", AttendedSessions = 18, TotalSessions = 21, LastCheckInText = "Tue 11 Nov, 10:02" },
                new() { LatestLogId = 5, FullName = "Aisha Patel", StudentNumber = "22240687", ProgrammeName = "Software Engineering", AttendedSessions = 23, TotalSessions = 25, LastCheckInText = "Tue 11 Nov, 10:03" }
            };
        }

        public class StudentRow
        {
            public int LatestLogId { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string StudentNumber { get; set; } = string.Empty;
            public string ProgrammeName { get; set; } = string.Empty;
            public int AttendedSessions { get; set; }
            public int TotalSessions { get; set; }
            public string LastCheckInText { get; set; } = string.Empty;

            public int AttendancePercent => TotalSessions > 0
                ? (int)Math.Round((double)AttendedSessions / TotalSessions * 100)
                : 0;

            public string Initials
            {
                get
                {
                    var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0) return "?";
                    if (parts.Length == 1) return parts[0][0].ToString().ToUpperInvariant();
                    return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
                }
            }
        }
    }
}