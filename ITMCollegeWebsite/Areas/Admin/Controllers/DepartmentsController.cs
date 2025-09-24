using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DepartmentsController : Controller
    {
        private readonly AppDbContext _db;
        public DepartmentsController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            // Load departments with related data for statistics
            var departments = await _db.Departments
                .Include(d => d.Courses)
                .Include(d => d.Faculties)
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .ToListAsync();

            // Calculate additional statistics
            var totalStudents = await _db.Users
                .Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id &&
                    _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Student")))
                .CountAsync();

            // Calculate students per department (through admissions to department courses)
            var departmentStudentCounts = new Dictionary<Guid, int>();
            foreach (var dept in departments)
            {
                if (dept.Courses?.Any() == true)
                {
                    var courseCodes = dept.Courses.Select(c => c.Code).ToList();
                    var studentsInDept = await _db.Admissions
                        .Where(a => courseCodes.Contains(a.CourseCode) && a.Status == AdmissionStatus.Enrolled)
                        .CountAsync();
                    departmentStudentCounts[dept.Id] = studentsInDept;
                }
                else
                {
                    departmentStudentCounts[dept.Id] = 0;
                }
            }

            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalFaculty = departments.Sum(d => d.Faculties?.Count ?? 0);
            ViewBag.TotalCourses = departments.Sum(d => d.Courses?.Count ?? 0);
            ViewBag.DepartmentStudentCounts = departmentStudentCounts;

            return View(departments);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var department = await _db.Departments
                .Include(d => d.Courses)
                    .ThenInclude(c => c.Subjects)
                .Include(d => d.Faculties)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null) return NotFound();
            return View(department);
        }

        [HttpGet]
        public IActionResult Create() => View(new Department());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department model)
        {
            if (!ModelState.IsValid) return View(model);
            _db.Departments.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var item = await _db.Departments.FindAsync(id);
            if (item == null) return NotFound();
            ViewBag.DepartmentId = id;
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Department model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _db.Departments.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var item = await _db.Departments.FindAsync(id);
            if (item != null) { _db.Departments.Remove(item); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> TestDepartments()
        {
            var departments = await _db.Departments.AsNoTracking().ToListAsync();
            return Json(new { 
                Count = departments.Count, 
                Departments = departments.Select(d => new { d.Id, d.Name, d.Code }) 
            });
        }
    }
}


