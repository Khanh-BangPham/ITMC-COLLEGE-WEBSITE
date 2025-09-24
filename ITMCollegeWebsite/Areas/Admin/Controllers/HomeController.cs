using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db) { _db = db; }
        public async Task<IActionResult> Index()
        {
            var kpis = new
            {
                NewApplications = await _db.Admissions.Where(a => a.Status == AdmissionStatus.Waiting).CountAsync(),
                TotalStudents = await _db.Admissions.Where(a => a.Status == AdmissionStatus.Enrolled).CountAsync(),
                MonthlyRevenue = await _db.Payments.Where(p => p.Status == PaymentStatus.Completed && p.CompletedAtUtc >= DateTime.UtcNow.AddMonths(-1)).SumAsync(p => p.Amount),
                ActiveFaculty = await _db.Faculties.CountAsync()
            };
            ViewBag.Kpis = kpis;

            // Recent applications for dashboard table
            var recentApplications = await _db.Admissions
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAtUtc)
                .Take(5)
                .ToListAsync();
            ViewBag.RecentApplications = recentApplications;

            return View();
        }
    }
}


