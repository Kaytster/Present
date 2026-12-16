using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Present.Models;

namespace Present.Pages.Login
{
    public class PasswordModel : PageModel
    {
        //public void OnGet()
        //{
        //}

        private readonly PresentDbHelper _db;
        public PasswordModel(PresentDbHelper db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public string? UniEmail { get; set; }

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public string? StatusMessage { get; set; }
        public int? MatchedAccountId { get; set; }
        public string? MatchedName { get; set; }

        public IActionResult OnGet(string? email)
        {
            if (!string.IsNullOrWhiteSpace(email))
            {
                UniEmail = email.Trim();
            }
            if (string.IsNullOrWhiteSpace(UniEmail))
            {
                return RedirectToPage("/Login/Username");
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            string normalEmail = (UniEmail ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(normalEmail))
            {
                return RedirectToPage("/Login/Username");
            }
            if (string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Please enter your Password";
                return Page();
            }

            using var connection = _db.OpenConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT "AccountID", "FirstName", "LastName", "Password"
                FROM "User"
                WHERE LOWER("UniEmail") = LOWER($email)
                LIMIT 1;
                """;
            cmd.Parameters.AddWithValue("$email", normalEmail);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                int accountId = reader.GetInt32(0);
                string fullName = $"{reader.GetString(1)} {reader.GetString(2)}";
                string storedPassword = reader.GetString(3);

                if (Password == storedPassword)
                {
                    MatchedAccountId = accountId;
                    MatchedName = fullName;
                    HttpContext.Session.SetInt32("AccountID", accountId);

                    string? roleValue = null;

                    using var roleCmd = connection.CreateCommand();
                    roleCmd.CommandText = """
                        SELECT *
                        FROM "UserRole"
                        WHERE "AccountID" = $accountId
                        LIMIT 1;
                        """;
                    roleCmd.Parameters.AddWithValue("$accountId", accountId);

                    using var roleReader = roleCmd.ExecuteReader();
                    if (roleReader.Read())
                    {
                        for (int i = 0; i < roleReader.FieldCount; i++)
                        {
                            string colName = roleReader.GetName(i);
                            if (!string.Equals(colName, "AccountID", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(colName, "UserRoleID", StringComparison.OrdinalIgnoreCase) &&
                                !roleReader.IsDBNull(i))
                            {
                                roleValue = roleReader.GetValue(i).ToString();
                                break;
                            }
                        }
                    }

                    if (roleValue == "4")
                    {
                        return RedirectToPage("/Students/StudentList", new { accountId });
                    }

                    if (!string.IsNullOrEmpty(roleValue))
                    {
                        return RedirectToPage("/Dashboard/StaffDash", new { accountId });
                    }

                    return RedirectToPage("/Dashboard/StudentDash", new { accountId });
                }

                StatusMessage = "Incorrect password";
                return Page();
            }

            StatusMessage = "No account found";
            return Page();
        }
    }
}
