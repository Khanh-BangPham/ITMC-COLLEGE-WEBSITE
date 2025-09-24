using ITMCollegeWebsite.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class CatalogController : Controller
    {
        private readonly AppDbContext _db;
        public CatalogController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            var courses = await _db.Courses.Include(c => c.Department).Include(c => c.Subjects).ToListAsync();
            var departments = await _db.Departments.Include(d => d.Courses).ToListAsync();
            var faculties = await _db.Faculties.Include(f => f.Department).ToListAsync();
            var facilities = await _db.Facilities.ToListAsync();
            
            ViewBag.Courses = courses;
            ViewBag.Departments = departments;
            ViewBag.Faculties = faculties;
            ViewBag.Facilities = facilities;
            
            return View();
        }

        public async Task<IActionResult> Courses()
        {
            var data = await _db.Courses.Include(c => c.Department).Include(c => c.Subjects).ToListAsync();
            return View(data);
        }

        public async Task<IActionResult> Departments()
        {
            var data = await _db.Departments.Include(d => d.Courses).ToListAsync();
            return View(data);
        }

        public async Task<IActionResult> Faculty()
        {
            var data = await _db.Faculties.Include(f => f.Department).ToListAsync();
            return View(data);
        }

        public async Task<IActionResult> Facilities()
        {
            var data = await _db.Facilities.ToListAsync();
            return View(data);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            // Try to find course by code or ID
            var course = await _db.Courses
                .Include(c => c.Department)
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Code.ToLower() == id.ToLower() || c.Id.ToString() == id);

            if (course == null)
            {
                // If no course found, try to find department
                var department = await _db.Departments
                    .Include(d => d.Courses)
                    .ThenInclude(c => c.Subjects)
                    .FirstOrDefaultAsync(d => d.Code.ToLower() == id.ToLower() || d.Id.ToString() == id);

                if (department != null)
                {
                    ViewBag.Type = "Department";
                    return View("DepartmentDetails", department);
                }

                return NotFound();
            }

            ViewBag.Type = "Course";
            return View("CourseDetails", course);
        }
    }
}
