using ITMCollegeWebsite.Services;
using Microsoft.AspNetCore.Mvc;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class PaymentController : Controller
    {
        private readonly IPaymentService _payments;
        private readonly AppDbContext _db;
        private readonly IClassAssignmentService _assign;
        private readonly IStudentAccountService _account;
        private readonly IEmailService _email;
        private readonly IAiContentService _ai;
        public PaymentController(IPaymentService payments, AppDbContext db, IClassAssignmentService assign, IStudentAccountService account, IEmailService email, IAiContentService ai) { _payments = payments; _db = db; _assign = assign; _account = account; _email = email; _ai = ai; }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string studentId, decimal amount)
        {
            var approvalUrl = await _payments.CreateOrderAsync(studentId, amount, "USD");
            if (approvalUrl.StartsWith("http"))
                return Redirect(approvalUrl);
            TempData["OrderId"] = approvalUrl;
            return RedirectToAction("Receipt");
        }

        [HttpPost]
        public async Task<IActionResult> Webhook()
        {
            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync();
            var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());
            await _payments.HandleWebhookAsync(payload, headers);
            // Minimal completion flow (simulate): mark payment completed and enroll if found
            var captureId = Guid.NewGuid().ToString("N");
            var last = await _db.Payments.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync();
            if (last != null)
            {
                last.Status = PaymentStatus.Completed;
                last.CaptureId = captureId;
                last.CompletedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                var adm = await _db.Admissions.FirstOrDefaultAsync(a => a.StudentId == last.StudentId);
                if (adm != null)
                {
                    adm.Status = Models.AdmissionStatus.Enrolled;
                    await _db.SaveChangesAsync();

                    await _assign.AssignAsync(adm.StudentId, adm.CourseCode);
                    await _account.CreateOrResetStudentAccountAsync(adm.Email, adm.StudentId);

                    var pdf = PdfGenerator.GenerateSimplePdf("Timetable", $"Welcome {adm.FirstName}! Your class is ready.");
                    var ics = IcsGenerator.GenerateSingleEvent("Orientation", DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddDays(7).AddHours(2));
                    var body = await _ai.GenerateEmailAsync("Enrollment Success", adm.FirstName, $"Login with {adm.Email}. StudentID {adm.StudentId}");
                    await _email.SendAsync(adm.Email, "Enrollment Success", body, ("Timetable.pdf", "application/pdf", pdf), ("Orientation.ics", "text/calendar", ics));
                }
            }
            return Ok();
        }

        public IActionResult Receipt() => View();

        [HttpGet]
        public IActionResult Success(string token)
        {
            TempData["Success"] = "Payment approved. You'll receive a confirmation email shortly.";
            return View();
        }

        [HttpGet]
        public IActionResult Cancel()
        {
            TempData["Error"] = "Payment was cancelled.";
            return View();
        }
    }
}
