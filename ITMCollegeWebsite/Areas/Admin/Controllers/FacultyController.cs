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
    public class FacultyController : Controller
    {
        private readonly AppDbContext _db;
        public FacultyController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(Guid? departmentId = null)
        {
            var query = _db.Faculties.Include(f => f.Department).AsNoTracking();

            if (departmentId.HasValue)
            {
                query = query.Where(f => f.DepartmentId == departmentId.Value);
                var department = await _db.Departments.FindAsync(departmentId.Value);
                ViewBag.DepartmentName = department?.Name;
                ViewBag.DepartmentId = departmentId.Value;
            }

            var list = await query.OrderBy(f => f.FullName).ToListAsync();
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var faculty = await _db.Faculties
                .Include(f => f.Department)
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (faculty == null) return NotFound();
            return View(faculty);
        }

        [HttpGet]
        public async Task<IActionResult> Create(Guid? departmentId = null)
        {
            ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", departmentId);
            var faculty = new Faculty();
            if (departmentId.HasValue)
            {
                faculty.DepartmentId = departmentId.Value;
            }
            return View(faculty);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Faculty model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", model.DepartmentId);
                return View(model);
            }
            _db.Faculties.Add(model);
            await _db.SaveChangesAsync();

            // Redirect back to department-filtered view if applicable
            if (model.DepartmentId != Guid.Empty)
            {
                return RedirectToAction(nameof(Index), new { departmentId = model.DepartmentId });
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var item = await _db.Faculties.FindAsync(id);
            if (item == null) return NotFound();
            ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", item.DepartmentId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Faculty model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = new SelectList(await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name", model.DepartmentId);
                return View(model);
            }
            _db.Faculties.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var item = await _db.Faculties.FindAsync(id);
            if (item != null) { _db.Faculties.Remove(item); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }
    }
}


