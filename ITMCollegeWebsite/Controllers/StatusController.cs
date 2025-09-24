using ITMCollegeWebsite.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class StatusController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILogger<StatusController> _logger;
        private readonly IConfiguration _config;
        private readonly ITMCollegeWebsite.Services.IEmailService _email;
        private readonly ITMCollegeWebsite.Services.IOtpRateLimitService _rateLimitService;
        private static readonly TimeSpan OtpTtl = TimeSpan.FromMinutes(5);

        public StatusController(AppDbContext db, ILogger<StatusController> logger, IConfiguration config, ITMCollegeWebsite.Services.IEmailService email, ITMCollegeWebsite.Services.IOtpRateLimitService rateLimitService)
        {
            _db = db; _logger = logger; _config = config; _email = email; _rateLimitService = rateLimitService;
        }

        [HttpGet]
        public IActionResult Check()
        {
            return View();
        }

        [HttpGet]
        public IActionResult CheckStatus()
        {
            return RedirectToAction("Check");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendPasscode(string studentId)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

            // Check rate limiting
            var canRequest = await _rateLimitService.CanRequestOtpAsync(studentId, ipAddress, userAgent);
            if (!canRequest)
            {
                var cooldownTime = await _rateLimitService.GetCooldownTimeAsync(studentId, ipAddress);
                if (cooldownTime.HasValue)
                {
                    TempData["Error"] = $"Too many attempts. Please wait {cooldownTime.Value.Minutes} minutes before trying again.";
                }
                else
                {
                    var remainingAttempts = await _rateLimitService.GetRemainingAttemptsAsync(studentId, ipAddress);
                    TempData["Error"] = $"Rate limit exceeded. You have {remainingAttempts} attempts remaining this hour.";
                }
                return RedirectToAction("Check");
            }

            var adm = await _db.Admissions.FirstOrDefaultAsync(a => a.StudentId == studentId);
            if (adm == null)
            {
                // Record failed attempt
                await _rateLimitService.RecordOtpAttemptAsync(studentId, ipAddress, userAgent, false);
                TempData["Error"] = "StudentID not found";
                return RedirectToAction("Check");
            }

            var passcode = Random.Shared.Next(100000, 999999).ToString();
            adm.OtpHash = BCrypt.Net.BCrypt.HashPassword(passcode);
            adm.OtpExpiryUtc = DateTime.UtcNow.Add(OtpTtl);
            await _db.SaveChangesAsync();

            // Send templated email
            var variables = new Dictionary<string, object>
            {
                ["StudentId"] = studentId,
                ["Passcode"] = passcode
            };

            await _email.SendTemplatedEmailAsync(adm.Email, "StatusPasscode", variables);

            // Record successful attempt
            await _rateLimitService.RecordOtpAttemptAsync(studentId, ipAddress, userAgent, true);

            TempData["Info"] = "Passcode sent to your email.";
            return RedirectToAction("Check");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(string studentId, string passcode)
        {
            var adm = await _db.Admissions.FirstOrDefaultAsync(a => a.StudentId == studentId);
            if (adm == null) { TempData["Error"] = "StudentID not found"; return RedirectToAction("Check"); }
            if (adm.OtpExpiryUtc == null || adm.OtpExpiryUtc < DateTime.UtcNow || adm.OtpHash == null || !BCrypt.Net.BCrypt.Verify(passcode, adm.OtpHash))
            {
                TempData["Error"] = "Invalid or expired passcode"; return RedirectToAction("Check");
            }
            TempData["Status"] = adm.Status.ToString();
            return RedirectToAction("Check");
        }
    }
}
