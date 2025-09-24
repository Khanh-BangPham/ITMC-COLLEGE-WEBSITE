using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ITMCollegeWebsite.Data;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class EnrollmentsController : Controller
    {
        private readonly AppDbContext _db;
        public EnrollmentsController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            // Get enrollments data from database
            var enrollments = await _db.Admissions
                .Where(a => a.Status == Models.AdmissionStatus.Accepted)
                .Select(a => new {
                    Id = a.Id,
                    StudentName = a.FirstName + " " + a.LastName,
                    StudentEmail = a.Email,
                    CourseCode = a.CourseCode,
                    EnrollmentDate = a.ApplicationDate,
                    Status = a.Status
                })
                .ToListAsync();
                
            ViewBag.Enrollments = enrollments;
            return View();
        }

        public IActionResult Details(int id)
        {
            return View();
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(object model)
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Edit(int id)
        {
            return View();
        }

        [HttpPost]
        public IActionResult Edit(int id, object model)
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult BulkEnroll()
        {
            return View();
        }

        [HttpPost]
        public IActionResult BulkEnroll(object model)
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Drop(int id)
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Export()
        {
            return File(new byte[0], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "enrollments.xlsx");
        }
    }
}