using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ContentController : Controller
    {
        private readonly AppDbContext _db;
        public ContentController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            ViewBag.Events = await _db.Events.AsNoTracking().OrderByDescending(e => e.EventDateUtc).ToListAsync();
            ViewBag.Achievements = await _db.Achievements.AsNoTracking().OrderByDescending(a => a.DateUtc).ToListAsync();
            ViewBag.Facilities = await _db.Facilities.AsNoTracking().ToListAsync();
            return View();
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(string title, string description, DateTime eventDateUtc)
        {
            try
            {
                var eventItem = new EventItem 
                { 
                    Title = title, 
                    Description = description, 
                    EventDateUtc = eventDateUtc
                };
                
                _db.Events.Add(eventItem);
                await _db.SaveChangesAsync();
                
                TempData["Success"] = "Event created successfully!";
                return Json(new { success = true, message = "Event created successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error creating event: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAchievement(string title, string description, DateTime dateUtc)
        {
            try
            {
                var achievement = new Achievement 
                { 
                    Title = title, 
                    Description = description, 
                    DateUtc = dateUtc
                };
                
                _db.Achievements.Add(achievement);
                await _db.SaveChangesAsync();
                
                return Json(new { success = true, message = "Achievement created successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error creating achievement: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFacility(string name, string description)
        {
            try
            {
                var facility = new Facility 
                { 
                    Name = name, 
                    Description = description
                };
                
                _db.Facilities.Add(facility);
                await _db.SaveChangesAsync();
                
                return Json(new { success = true, message = "Facility created successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error creating facility: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            try
            {
                var eventItem = await _db.Events.FindAsync(id);
                if (eventItem != null)
                {
                    _db.Events.Remove(eventItem);
                    await _db.SaveChangesAsync();
                    return Json(new { success = true, message = "Event deleted successfully!" });
                }
                return Json(new { success = false, message = "Event not found!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting event: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAchievement(int id)
        {
            try
            {
                var achievement = await _db.Achievements.FindAsync(id);
                if (achievement != null)
                {
                    _db.Achievements.Remove(achievement);
                    await _db.SaveChangesAsync();
                    return Json(new { success = true, message = "Achievement deleted successfully!" });
                }
                return Json(new { success = false, message = "Achievement not found!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting achievement: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteFacility(int id)
        {
            try
            {
                var facility = await _db.Facilities.FindAsync(id);
                if (facility != null)
                {
                    _db.Facilities.Remove(facility);
                    await _db.SaveChangesAsync();
                    return Json(new { success = true, message = "Facility deleted successfully!" });
                }
                return Json(new { success = false, message = "Facility not found!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting facility: " + ex.Message });
            }
        }

        // Legacy method for backward compatibility
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEvent(string title, string description, DateTime eventDateUtc)
        {
            return await CreateEvent(title, description, eventDateUtc);
        }
    }
}


