using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CoursesController : Controller
    {
        private readonly AppDbContext _db;
        public CoursesController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string? departmentId)
        {
            var query = _db.Courses.Include(c => c.Department).AsNoTracking();
            
            if (!string.IsNullOrEmpty(departmentId) && Guid.TryParse(departmentId, out var deptId))
            {
                query = query.Where(c => c.DepartmentId == deptId);
            }
            
            var list = await query.OrderBy(c => c.Name).ToListAsync();
            ViewBag.DepartmentId = departmentId;
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var course = await _db.Courses
                .Include(c => c.Department)
                .Include(c => c.Subjects)
                .Include(c => c.Classes)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();
            return View(course);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name");
            return View(new Course());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", model.DepartmentId);
                return View(model);
            }
            _db.Courses.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var item = await _db.Courses.FindAsync(id);
            if (item == null) return NotFound();
            ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", item.DepartmentId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Course model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", model.DepartmentId);
                return View(model);
            }
            _db.Courses.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var item = await _db.Courses.FindAsync(id);
            if (item != null) { _db.Courses.Remove(item); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }
    }
}


