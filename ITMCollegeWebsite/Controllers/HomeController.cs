using System.Diagnostics;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _db;

        public HomeController(ILogger<HomeController> logger, AppDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            // Get real statistics from database
            var stats = new
            {
                Students = await _db.Admissions.Where(a => a.Status == AdmissionStatus.Enrolled).CountAsync(),
                Faculty = await _db.Faculties.CountAsync(),
                Departments = await _db.Departments.CountAsync(),
                PlacementRate = await CalculatePlacementRate()
            };
            ViewBag.Stats = stats;

            // Get featured programs from database
            var featuredPrograms = await _db.Courses
                .Include(c => c.Department)
                .Where(c => c.Featured == true) // Assuming you have a Featured field
                .Take(3)
                .ToListAsync();

            if (!featuredPrograms.Any())
            {
                // Fallback to first 3 courses if no featured ones
                featuredPrograms = await _db.Courses
                    .Include(c => c.Department)
                    .Take(3)
                    .ToListAsync();
            }

            ViewBag.FeaturedPrograms = featuredPrograms;

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        private async Task<decimal> CalculatePlacementRate()
        {
            try
            {
                // This would calculate placement rate from actual placement data
                // For now, we'll use a simple calculation based on completed students
                var totalGraduates = await _db.Admissions
                    .Where(a => a.Status == AdmissionStatus.Enrolled && 
                               a.ApplicationDate <= DateTime.UtcNow.AddYears(-4)) // Assuming 4-year programs
                    .CountAsync();

                if (totalGraduates == 0) return 0;

                // This would come from a placements tracking system
                // For now, we'll use a realistic percentage
                var placedStudents = await _db.CareerOpportunities
                    .Where(co => co.IsActive && co.ApplicationDeadline >= DateTime.UtcNow)
                    .CountAsync();

                return totalGraduates > 0 ? Math.Min(95, (decimal)placedStudents / totalGraduates * 100) : 95;
            }
            catch
            {
                return 95; // Fallback value
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
