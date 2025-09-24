using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Services;
using ITMCollegeWebsite.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FinanceController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<FinanceController> _logger;

        public FinanceController(AppDbContext db, UserManager<User> userManager, IEmailService emailService, ILogger<FinanceController> logger)
        {
            _db = db;
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var kpis = await GetFinancialKPIsAsync();
            ViewBag.FinancialKPIs = kpis;

            var recentTransactions = await _db.Payments
                .OrderByDescending(p => p.CreatedAt)
                .Take(10)
                .ToListAsync();

            var courseRevenue = await _db.Payments
                .Join(_db.Admissions, p => p.Email, a => a.Email, (p, a) => new { Payment = p, Admission = a })
                .GroupBy(x => x.Admission.CourseCode)
                .Select(g => new
                {
                    Course = g.Key,
                    Revenue = g.Sum(x => x.Payment.Amount),
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Revenue)
                .Take(5)
                .ToListAsync();

            ViewBag.RecentTransactions = recentTransactions;
            ViewBag.CourseRevenue = courseRevenue;

            return View();
        }

        public async Task<IActionResult> Fees()
        {
            var courses = await _db.Courses.Include(c => c.Department).OrderBy(c => c.Name).ToListAsync();
            var subjects = await _db.Subjects.Include(s => s.Course).OrderBy(s => s.Name).ToListAsync();

            ViewBag.Courses = courses;
            ViewBag.Subjects = subjects;

            return View();
        }

        public async Task<IActionResult> Transactions(string? search, DateTime? from, DateTime? to, string? status)
        {
            var query = _db.Payments.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Email.Contains(search) ||
                                        p.Description.Contains(search) ||
                                        p.PaymentId.Contains(search));
            }

            if (from.HasValue)
                query = query.Where(p => p.CreatedAt >= from.Value);

            if (to.HasValue)
                query = query.Where(p => p.CreatedAt <= to.Value);

            if (!string.IsNullOrEmpty(status))
            {
                if (Enum.TryParse<PaymentStatus>(status, out var paymentStatus))
                    query = query.Where(p => p.Status == paymentStatus);
            }

            var payments = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

            ViewBag.Search = search;
            ViewBag.From = from;
            ViewBag.To = to;
            ViewBag.Status = status;

            return View(payments);
        }

        public async Task<IActionResult> Reports()
        {
            var monthlyRevenue = await GetMonthlyRevenueAsync();
            var courseRevenue = await GetCourseRevenueAsync();
            var paymentMethods = await GetPaymentMethodStatsAsync();
            var outstandingPayments = await GetOutstandingPaymentsAsync();

            ViewBag.MonthlyRevenue = monthlyRevenue;
            ViewBag.CourseRevenue = courseRevenue;
            ViewBag.PaymentMethods = paymentMethods;
            ViewBag.OutstandingPayments = outstandingPayments;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCourseFee(Guid courseId, decimal fee)
        {
            try
            {
                var course = await _db.Courses.FindAsync(courseId);
                if (course == null) return NotFound();

                course.Fee = fee;
                await _db.SaveChangesAsync();

                return Json(new { success = true, message = "Course fee updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course fee for course {CourseId}", courseId);
                return Json(new { success = false, message = "Error updating course fee" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSubjectFee(Guid subjectId, decimal additionalFee)
        {
            try
            {
                var subject = await _db.Subjects.FindAsync(subjectId);
                if (subject == null) return NotFound();

                subject.AdditionalFee = additionalFee;
                await _db.SaveChangesAsync();

                return Json(new { success = true, message = "Subject fee updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating subject fee for subject {SubjectId}", subjectId);
                return Json(new { success = false, message = "Error updating subject fee" });
            }
        }

        public async Task<IActionResult> GenerateInvoice(string studentEmail)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Email == studentEmail);
            var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == studentEmail);
            var course = admission != null ? await _db.Courses.FirstOrDefaultAsync(c => c.Code == admission.CourseCode) : null;
            var payments = await _db.Payments.Where(p => p.Email == studentEmail).ToListAsync();

            if (student == null || admission == null || course == null)
                return NotFound();

            var outstandingAmount = course.Fee - payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);

            ViewBag.Student = student;
            ViewBag.Admission = admission;
            ViewBag.Course = course;
            ViewBag.Payments = payments;
            ViewBag.OutstandingAmount = outstandingAmount;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateInvoice(string studentEmail, decimal amount, string description)
        {
            try
            {
                var student = await _db.Users.FirstOrDefaultAsync(u => u.Email == studentEmail);
                if (student == null) return NotFound();

                // Create payment record as invoice
                var payment = new Payment
                {
                    PaymentId = $"INV-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}",
                    Email = studentEmail,
                    Amount = amount,
                    Description = description,
                    Status = PaymentStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Payments.Add(payment);
                await _db.SaveChangesAsync();

                // Send invoice email
                try
                {
                    var emailBody = $@"
                        <h2>Invoice Generated</h2>
                        <p>Dear {student.FirstName},</p>
                        <p>An invoice has been generated for your account:</p>
                        <ul>
                            <li>Invoice ID: {payment.PaymentId}</li>
                            <li>Amount: ${amount:F2}</li>
                            <li>Description: {description}</li>
                            <li>Due Date: {DateTime.Now.AddDays(30):MMMM dd, yyyy}</li>
                        </ul>
                        <p>Please log in to your student portal to make payment.</p>
                    ";

                    await _emailService.SendAsync(studentEmail, "Invoice Generated - ITM College", emailBody);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending invoice email to {Email}", studentEmail);
                }

                return Json(new { success = true, message = "Invoice generated and sent successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating invoice for {Email}", studentEmail);
                return Json(new { success = false, message = "Error generating invoice" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendPaymentReminder(string studentEmail)
        {
            try
            {
                var student = await _db.Users.FirstOrDefaultAsync(u => u.Email == studentEmail);
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == studentEmail);
                var course = admission != null ? await _db.Courses.FirstOrDefaultAsync(c => c.Code == admission.CourseCode) : null;
                var payments = await _db.Payments.Where(p => p.Email == studentEmail && p.Status == PaymentStatus.Completed).ToListAsync();

                if (student == null || course == null) return NotFound();

                var paidAmount = payments.Sum(p => p.Amount);
                var outstandingAmount = course.Fee - paidAmount;

                if (outstandingAmount <= 0)
                    return Json(new { success = false, message = "No outstanding payments for this student" });

                var emailBody = $@"
                    <h2>Payment Reminder</h2>
                    <p>Dear {student.FirstName},</p>
                    <p>This is a friendly reminder that you have an outstanding payment:</p>
                    <ul>
                        <li>Course: {course.Name}</li>
                        <li>Total Fee: ${course.Fee:F2}</li>
                        <li>Amount Paid: ${paidAmount:F2}</li>
                        <li>Outstanding: ${outstandingAmount:F2}</li>
                    </ul>
                    <p>Please log in to your student portal to complete your payment.</p>
                ";

                await _emailService.SendAsync(studentEmail, "Payment Reminder - ITM College", emailBody);

                return Json(new { success = true, message = "Payment reminder sent successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending payment reminder to {Email}", studentEmail);
                return Json(new { success = false, message = "Error sending payment reminder" });
            }
        }

        public async Task<IActionResult> ExportFinancialReport(DateTime? from, DateTime? to)
        {
            try
            {
                var fromDate = from ?? DateTime.Now.AddMonths(-1);
                var toDate = to ?? DateTime.Now;

                var payments = await _db.Payments
                    .Where(p => p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                    .OrderByDescending(p => p.CreatedAt)
                    .ToListAsync();

                var data = payments.Select(p => new (string header, string value)[]
                {
                    ("Payment ID", p.PaymentId),
                    ("Email", p.Email),
                    ("Amount", p.Amount.ToString("C")),
                    ("Description", p.Description),
                    ("Status", p.Status.ToString()),
                    ("Payment Date", p.CreatedAt.ToString("yyyy-MM-dd HH:mm")),
                    ("Payment Method", p.PaymentMethod ?? "N/A")
                }).ToList();

                var bytes = ExcelExporter.Export($"Financial Report {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}", data);
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"FinancialReport_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting financial report");
                return RedirectToAction(nameof(Reports));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(Guid paymentId)
        {
            try
            {
                var payment = await _db.Payments.FindAsync(paymentId);
                if (payment == null) return NotFound();

                payment.Status = PaymentStatus.Completed;
                payment.PaymentMethod = "Manual - Admin";
                await _db.SaveChangesAsync();

                return Json(new { success = true, message = "Payment marked as paid successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking payment {PaymentId} as paid", paymentId);
                return Json(new { success = false, message = "Error updating payment status" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefundPayment(Guid paymentId, string reason)
        {
            try
            {
                var payment = await _db.Payments.FindAsync(paymentId);
                if (payment == null) return NotFound();

                payment.Status = PaymentStatus.Refunded;
                payment.Description += $" - REFUNDED: {reason}";
                await _db.SaveChangesAsync();

                return Json(new { success = true, message = "Payment refunded successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refunding payment {PaymentId}", paymentId);
                return Json(new { success = false, message = "Error processing refund" });
            }
        }

        private async Task<object> GetFinancialKPIsAsync()
        {
            var totalRevenue = await _db.Payments.Where(p => p.Status == PaymentStatus.Completed).SumAsync(p => p.Amount);
            var monthlyRevenue = await _db.Payments.Where(p => p.Status == PaymentStatus.Completed && p.CreatedAt >= DateTime.Now.AddDays(-30)).SumAsync(p => p.Amount);
            var pendingPayments = await _db.Payments.Where(p => p.Status == PaymentStatus.Pending).SumAsync(p => p.Amount);
            var totalStudents = await _userManager.GetUsersInRoleAsync("Student");

            return new
            {
                TotalRevenue = totalRevenue,
                MonthlyRevenue = monthlyRevenue,
                PendingPayments = pendingPayments,
                ActiveStudents = totalStudents.Count(s => s.IsActive),
                AveragePayment = totalStudents.Any() ? totalRevenue / totalStudents.Count : 0
            };
        }

        private async Task<List<object>> GetMonthlyRevenueAsync()
        {
            var sixMonthsAgo = DateTime.Now.AddMonths(-6);
            return await _db.Payments
                .Where(p => p.Status == PaymentStatus.Completed && p.CreatedAt >= sixMonthsAgo)
                .GroupBy(p => new { Year = p.CreatedAt.Year, Month = p.CreatedAt.Month })
                .Select(g => new
                {
                    Month = $"{g.Key.Year}-{g.Key.Month:00}",
                    Revenue = g.Sum(p => p.Amount),
                    Count = g.Count()
                })
                .OrderBy(x => x.Month)
                .Cast<object>()
                .ToListAsync();
        }

        private async Task<List<object>> GetCourseRevenueAsync()
        {
            return await _db.Payments
                .Where(p => p.Status == PaymentStatus.Completed)
                .Join(_db.Admissions, p => p.Email, a => a.Email, (p, a) => new { Payment = p, Admission = a })
                .Join(_db.Courses, x => x.Admission.CourseCode, c => c.Code, (x, c) => new { x.Payment, Course = c })
                .GroupBy(x => x.Course.Name)
                .Select(g => new
                {
                    Course = g.Key,
                    Revenue = g.Sum(x => x.Payment.Amount),
                    Students = g.Select(x => x.Payment.Email).Distinct().Count()
                })
                .OrderByDescending(x => x.Revenue)
                .Cast<object>()
                .ToListAsync();
        }

        private async Task<List<object>> GetPaymentMethodStatsAsync()
        {
            return await _db.Payments
                .Where(p => p.Status == PaymentStatus.Completed)
                .GroupBy(p => p.PaymentMethod ?? "Unknown")
                .Select(g => new
                {
                    Method = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(p => p.Amount)
                })
                .OrderByDescending(x => x.Amount)
                .Cast<object>()
                .ToListAsync();
        }

        private async Task<List<object>> GetOutstandingPaymentsAsync()
        {
            var studentsWithAdmissions = await _db.Admissions
                .Where(a => a.Status == AdmissionStatus.Enrolled)
                .Join(_db.Courses, a => a.CourseCode, c => c.Code, (a, c) => new { Admission = a, Course = c })
                .ToListAsync();

            var outstandingList = new List<object>();

            foreach (var item in studentsWithAdmissions)
            {
                var payments = await _db.Payments
                    .Where(p => p.Email == item.Admission.Email && p.Status == PaymentStatus.Completed)
                    .SumAsync(p => p.Amount);

                var outstanding = item.Course.Fee - payments;
                if (outstanding > 0)
                {
                    outstandingList.Add(new
                    {
                        StudentName = $"{item.Admission.FirstName} {item.Admission.LastName}",
                        Email = item.Admission.Email,
                        Course = item.Course.Name,
                        TotalFee = item.Course.Fee,
                        Paid = payments,
                        Outstanding = outstanding
                    });
                }
            }

            return outstandingList.OrderByDescending(x => ((dynamic)x).Outstanding).ToList();
        }
    }
}