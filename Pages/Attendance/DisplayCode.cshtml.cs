using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Cryptography;
using System.Text;

namespace Present.Pages.Attendance
{
    public class DisplayCodeModel : PageModel
    {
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
