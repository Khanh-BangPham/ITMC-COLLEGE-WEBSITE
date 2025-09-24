using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FacilitiesController : Controller
    {
        private readonly AppDbContext _db;
        public FacilitiesController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            return View(await _db.Facilities.AsNoTracking().OrderBy(f => f.Name).ToListAsync());
        }

        [HttpGet]
        public IActionResult Create() => View(new Facility());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Facility model)
        {
            if (!ModelState.IsValid) return View(model);
            _db.Facilities.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var item = await _db.Facilities.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Facility model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _db.Facilities.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var item = await _db.Facilities.FindAsync(id);
            if (item != null) { _db.Facilities.Remove(item); await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }
    }
}


