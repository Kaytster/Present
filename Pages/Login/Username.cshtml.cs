using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;
using Present.Pages.Home;
using System.Data;

namespace Present.Pages.Login
{
    public class UsernameModel : PageModel
    {
        //public void OnGet()
        //{
        //}

        private readonly PresentDbHelper _db;
        public UsernameModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty]
        public string UniEmail { get; set; } = string.Empty;

        public string? StatusMessage { get; set; }
        public int? MatchedAccountId { get; set; }
        public string? MatchedName { get; set; }

        public IActionResult OnPost()
        {
            string normalEmail = UniEmail.Trim();
            if (string.IsNullOrWhiteSpace(normalEmail))
            {
                StatusMessage = "Please enter your University email address";
                return Page();
            }

            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "AccountID", "FirstName", "LastName"
                FROM "User"
                WHERE LOWER("UniEmail") = LOWER($email)
                LIMIT 1;
                """;
            cmd.Parameters.AddWithValue("$email", normalEmail);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                MatchedAccountId = reader.GetInt32(0);
                MatchedName = $"{reader.GetString(1)} {reader.GetString(2)}";
                StatusMessage = $"Email found for {MatchedName} {MatchedAccountId}";
                return RedirectToPage("/Login/Password", new { email = normalEmail });
            }
            else
            {
                StatusMessage = $"No account found. for {normalEmail}";
                return Page();
            }
        }
    }
}
