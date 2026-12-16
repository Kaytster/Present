using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Cryptography;
using System.Text;
using Present.Models;

namespace Present.Pages.Attendance
{
    public class DisplayCodeModel : PageModel
    {
        private readonly PresentDbHelper _db;
        public DisplayCodeModel(PresentDbHelper db)
        {
            _db = db;
        }

        public int RefreshIntervalSeconds { get; set; } = 30; //Setting refresh to 30s for testing

        public string CurrentCode { get; set; } = "000000"; //Default Code
        public int SecondsRemaining { get; set; }
        public int AccountId { get; set; }
        public void OnGet()
        {
            AccountId = HttpContext.Session.GetInt32("AccountID") ?? 0;

            long unixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long bucket = unixSeconds / RefreshIntervalSeconds;
            SecondsRemaining = RefreshIntervalSeconds - (int)(unixSeconds % RefreshIntervalSeconds);

            CurrentCode = GeneratedCodeForBucket(bucket, AccountId);
            Console.WriteLine("OnGet Working");

            SaveActiveCodeToDb(CurrentCode, classId: 4, status: "Open");
        }

        private void SaveActiveCodeToDb(string codeValue, int classId, string status)
        {
            using var connection = _db.OpenConnection();

            using var updateCmd = connection.CreateCommand();
            updateCmd.CommandText = """
                UPDATE "CodeLog"
                SET "CodeValue" = $codeValue,
                    "Status" = $status
                WHERE "ClassID" = $classId;
                """;
            updateCmd.Parameters.AddWithValue("$codeValue", codeValue);
            updateCmd.Parameters.AddWithValue("$status", status);
            updateCmd.Parameters.AddWithValue("$classId", classId);

            int rowsAffected = updateCmd.ExecuteNonQuery();
            if (rowsAffected == 0)
            {
                using var insertCmd = connection.CreateCommand();
                insertCmd.CommandText = """
                    INSERT INTO "CodeLog" ("CodeValue", "ClassID", "Status")
                    VALUES ($codeValue, $classId, $status);
                    """;
                insertCmd.Parameters.AddWithValue("$codeValue", codeValue);
                insertCmd.Parameters.AddWithValue("$classId", classId);
                insertCmd.Parameters.AddWithValue("$status", status);
                insertCmd.ExecuteNonQuery();
            }
        }

        public static string GeneratedCodeForBucket(long bucket, int staffAccountId = 0)
        {
            string seed = $"present-checkin:{staffAccountId}:{bucket}";
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
            int number = BitConverter.ToInt32(hash, 0) & 0x7FFFFFFF;
            return (number % 1_000_000).ToString("D6");
        }
    }
}
