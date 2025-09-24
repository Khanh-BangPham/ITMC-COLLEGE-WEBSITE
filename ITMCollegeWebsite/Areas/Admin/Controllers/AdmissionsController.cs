using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Services;
using ITMCollegeWebsite.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdmissionsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILogger<AdmissionsController> _logger;
        private readonly IEmailService _email;
        private readonly IAiContentService _ai;
        public AdmissionsController(AppDbContext db, ILogger<AdmissionsController> logger, IEmailService email, IAiContentService ai) { _db = db; _logger = logger; _email = email; _ai = ai; }

        public async Task<IActionResult> Index(string? status, string? course, string? search, DateTime? date_from)
        {
            IQueryable<Admission> q = _db.Admissions.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AdmissionStatus>(status, out var st))
                q = q.Where(a => a.Status == st);

            if (!string.IsNullOrWhiteSpace(course))
                q = q.Where(a => a.CourseCode.Contains(course));

            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(a => a.FirstName.Contains(search) || a.LastName.Contains(search) || a.Email.Contains(search) || a.Phone.Contains(search));

            if (date_from.HasValue)
                q = q.Where(a => a.ApplicationDate >= date_from.Value);

            var data = await q.OrderByDescending(a => a.CreatedAtUtc).ToListAsync();

            // Get distinct courses for filter dropdown
            var courses = await _db.Admissions.AsNoTracking()
                .Select(a => a.CourseCode)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Course = course;
            ViewBag.Search = search;
            ViewBag.DateFrom = date_from?.ToString("yyyy-MM-dd");
            ViewBag.Courses = courses;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(Guid id, string actionType, string? note)
        {
            var a = await _db.Admissions.FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            switch (actionType)
            {
                case "accept": a.Status = AdmissionStatus.Accepted; a.AcceptanceNote = note; break;
                case "reject": a.Status = AdmissionStatus.Rejected; a.RejectionNote = note; break;
                case "need": a.Status = AdmissionStatus.NeedInfo; a.NeedInfoNote = note; break;
            }
            await _db.SaveChangesAsync();

            // Set success message
            TempData["SuccessMessage"] = $"Application status updated to {a.Status}";

            // Send status email (simple template)
            try
            {
                var body = actionType switch
                {
                    "accept" => await _ai.GenerateEmailAsync("Acceptance", a.FirstName, $"StudentID {a.StudentId}. {a.AcceptanceNote}"),
                    "reject" => await _ai.GenerateEmailAsync("Rejection", a.FirstName, a.RejectionNote ?? string.Empty),
                    "need" => await _ai.GenerateEmailAsync("Request More Information", a.FirstName, a.NeedInfoNote ?? string.Empty),
                    _ => await _ai.GenerateEmailAsync("Application Confirmation", a.FirstName, $"Your StudentID is {a.StudentId}")
                };
                await _email.SendAsync(a.Email, $"Application Status: {a.Status}", body);
                TempData["SuccessMessage"] += " and email notification sent";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email notification for admission {id}", id);
                TempData["SuccessMessage"] += " (email notification failed)";
            }
            return Redirect("/Admin/Admissions");
        }

        public async Task<FileResult> ExportPdf()
        {
            var list = await _db.Admissions.AsNoTracking().OrderBy(a => a.Status).ToListAsync();
            var body = string.Join("\n", list.Select(a => $"{a.StudentId} - {a.FirstName} {a.LastName} - {a.Status}"));
            var pdf = PdfGenerator.GenerateSimplePdf("Admissions Report", body);
            return File(pdf, "application/pdf", "Admissions.pdf");
        }

        public async Task<FileResult> ExportExcel()
        {
            var list = await _db.Admissions.AsNoTracking().OrderBy(a => a.CreatedAtUtc).ToListAsync();
            var rows = list.Select(a => new (string header, string value)[]
            {
                ("StudentId", a.StudentId),
                ("Name", $"{a.FirstName} {a.LastName}"),
                ("Email", a.Email),
                ("Course", a.CourseCode),
                ("Status", a.Status.ToString())
            });
            var bytes = ExcelExporter.Export("Admissions", rows);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Admissions.xlsx");
        }

        // Review & Approve action for pending applications
        public async Task<IActionResult> Review()
        {
            var pendingApplications = await _db.Admissions
                .AsNoTracking()
                .Where(a => a.Status == AdmissionStatus.Waiting || a.Status == AdmissionStatus.NeedInfo)
                .OrderByDescending(a => a.CreatedAtUtc)
                .ToListAsync();

            ViewBag.Title = "Review & Approve Applications";
            ViewBag.Breadcrumb = "Review & Approve";
            return View(pendingApplications);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var admission = await _db.Admissions
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (admission == null) return NotFound();
            return View(admission);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Admission());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Admission model)
        {
            if (!ModelState.IsValid) return View(model);

            // Generate unique student ID
            model.StudentId = $"STU{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}";
            model.ApplicationDate = DateTime.UtcNow;
            model.Status = AdmissionStatus.Waiting;

            _db.Admissions.Add(model);
            await _db.SaveChangesAsync();
            return Redirect("/Admin/Admissions");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var admission = await _db.Admissions.FindAsync(id);
            if (admission == null) return NotFound();
            return View(admission);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Admission model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            _db.Admissions.Update(model);
            await _db.SaveChangesAsync();
            return Redirect("/Admin/Admissions");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var admission = await _db.Admissions.FindAsync(id);
            if (admission != null)
            {
                _db.Admissions.Remove(admission);
                await _db.SaveChangesAsync();
            }
            return Redirect("/Admin/Admissions");
        }
    }
}


