using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class SelectionController : Controller
    {
        private readonly AppDbContext _db;
        public SelectionController(AppDbContext db) { _db = db; }

        [HttpGet]
        public async Task<IActionResult> Subjects(string studentId)
        {
            if (string.IsNullOrWhiteSpace(studentId)) return BadRequest();
            var adm = await _db.Admissions.AsNoTracking().FirstOrDefaultAsync(a => a.StudentId == studentId);
            if (adm == null || adm.Status != AdmissionStatus.Accepted) { TempData["Error"] = "Not accepted or not found."; return RedirectToAction("Check", "Status"); }
            var course = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Code == adm.CourseCode);
            if (course == null) return NotFound();
            var optional = await _db.Subjects.AsNoTracking().Where(s => s.CourseId == course.Id && s.Type == SubjectType.Optional).ToListAsync();
            var selected = await _db.AdmissionSubjects.AsNoTracking().Where(s => s.StudentId == studentId).Select(s => s.SubjectCode).ToListAsync();
            ViewBag.StudentId = studentId;
            ViewBag.Course = course;
            ViewBag.Selected = selected;
            return View(optional);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(string studentId, string[] subjectCodes)
        {
            var adm = await _db.Admissions.FirstOrDefaultAsync(a => a.StudentId == studentId);
            if (adm == null) return NotFound();
            var existing = _db.AdmissionSubjects.Where(s => s.StudentId == studentId);
            _db.AdmissionSubjects.RemoveRange(existing);
            foreach (var code in subjectCodes.Distinct())
            {
                _db.AdmissionSubjects.Add(new AdmissionSubject { StudentId = studentId, SubjectCode = code });
            }
            await _db.SaveChangesAsync();
            TempData["Saved"] = true;
            return RedirectToAction("Subjects", new { studentId });
        }
    }
}
