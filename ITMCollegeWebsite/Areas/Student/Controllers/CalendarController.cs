using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class CalendarController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<CalendarController> _logger;

        public CalendarController(AppDbContext db, UserManager<User> userManager, ILogger<CalendarController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var upcomingEvents = await _db.Events
                    .Where(e => e.IsActive && e.EventDate >= DateTime.UtcNow)
                    .OrderBy(e => e.EventDate)
                    .Take(10)
                    .Select(e => new {
                        Id = e.Id,
                        Title = e.Title,
                        StartDate = e.EventDate,
                        EndDate = e.EventDate,
                        Type = GetEventType(e.Title),
                        IsImportant = e.Title.ToLower().Contains("exam") || e.Title.ToLower().Contains("deadline"),
                        Color = GetEventColor(e.Title),
                        Description = e.Description,
                        Location = e.Location
                    })
                    .ToListAsync();

                var academicEvents = await _db.Events
                    .Where(e => e.IsActive)
                    .OrderBy(e => e.EventDate)
                    .Select(e => new {
                        Date = e.EventDate,
                        Title = e.Title,
                        Type = GetEventType(e.Title),
                        Description = e.Description
                    })
                    .ToListAsync();

                var calendarData = new
                {
                    CurrentSemester = "Current Semester",
                    CurrentDate = DateTime.UtcNow,
                    UpcomingEvents = upcomingEvents,
                    AcademicEvents = academicEvents,
                    ImportantDates = new[]
                    {
                        new { Date = DateTime.UtcNow.AddDays(30), Title = "Next Important Date", Type = "Academic" }
                    }
                };

                ViewBag.CalendarData = calendarData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading calendar for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load calendar at this time.";
                ViewBag.CalendarData = new { UpcomingEvents = new List<object>(), AcademicEvents = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> Events()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var events = await _db.Events
                    .Where(e => e.IsActive)
                    .OrderByDescending(e => e.EventDate)
                    .Select(e => new {
                        Id = e.Id,
                        Title = e.Title,
                        Description = e.Description,
                        Date = e.EventDate,
                        Location = e.Location,
                        Type = GetEventType(e.Title),
                        IsPast = e.EventDate < DateTime.UtcNow
                    })
                    .ToListAsync();

                ViewBag.Events = events;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading events for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load events at this time.";
                ViewBag.Events = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> EventDetails(Guid eventId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var eventItem = await _db.Events
                    .FirstOrDefaultAsync(e => e.Id == eventId && e.IsActive);

                if (eventItem == null)
                {
                    ViewBag.ErrorMessage = "Event not found.";
                    return View();
                }

                var eventDetails = new
                {
                    Id = eventItem.Id,
                    Title = eventItem.Title,
                    Description = eventItem.Description,
                    Date = eventItem.EventDate,
                    Location = eventItem.Location,
                    Type = GetEventType(eventItem.Title),
                    ImagePath = eventItem.ImagePath,
                    IsPast = eventItem.EventDate < DateTime.UtcNow
                };

                ViewBag.EventDetails = eventDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading event details for event {EventId}", eventId);
                ViewBag.ErrorMessage = "Unable to load event details at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Schedule()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs.Teacher)
                    .Where(t => t.ClassSection != null)
                    .Select(t => new {
                        Id = t.Id,
                        DayOfWeek = t.DayOfWeek,
                        StartTime = t.StartTime,
                        EndTime = t.EndTime,
                        Subject = t.Subject,
                        Room = t.Room,
                        CourseName = t.ClassSection != null && t.ClassSection.Course != null ? t.ClassSection.Course.Name : "Unknown",
                        TeacherName = t.ClassSection != null && t.ClassSection.Teacher != null ?
                                    (t.ClassSection.Teacher.FirstName + " " + t.ClassSection.Teacher.LastName) : "TBA"
                    })
                    .ToListAsync();

                var scheduleByDay = timetableEntries
                    .GroupBy(t => t.DayOfWeek)
                    .ToDictionary(g => g.Key, g => g.OrderBy(t => t.StartTime).ToList());

                ViewBag.Schedule = scheduleByDay;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading schedule for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load schedule at this time.";
                ViewBag.Schedule = new Dictionary<DayOfWeek, List<object>>();
                return View();
            }
        }

        public async Task<IActionResult> Assignments()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var registeredSubjectIds = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Select(s => s.SubjectId)
                    .ToListAsync();

                var assignments = await _db.Assignments
                    .Where(a => registeredSubjectIds.Contains(a.SubjectId))
                    .Include(a => a.Subject)
                    .Include(a => a.Faculty)
                    .OrderBy(a => a.DueDate)
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Description = a.Description,
                        DueDate = a.DueDate,
                        Subject = a.Subject != null ? a.Subject.Name : "Unknown",
                        Faculty = a.Faculty != null ? (a.Faculty.FirstName + " " + a.Faculty.LastName) : "Unknown",
                        MaxPoints = a.MaxPoints,
                        IsOverdue = a.DueDate < DateTime.UtcNow,
                        DaysUntilDue = (a.DueDate - DateTime.UtcNow).Days
                    })
                    .ToListAsync();

                ViewBag.Assignments = assignments;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load assignments at this time.";
                ViewBag.Assignments = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Exams()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var examEvents = await _db.Events
                    .Where(e => e.IsActive && (e.Title.ToLower().Contains("exam") || e.Title.ToLower().Contains("test")))
                    .OrderBy(e => e.EventDate)
                    .Select(e => new {
                        Id = e.Id,
                        Title = e.Title,
                        Date = e.EventDate,
                        Location = e.Location,
                        Description = e.Description,
                        IsPast = e.EventDate < DateTime.UtcNow,
                        DaysUntil = (e.EventDate - DateTime.UtcNow).Days
                    })
                    .ToListAsync();

                ViewBag.Exams = examEvents;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading exams for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load exams at this time.";
                ViewBag.Exams = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> GetEventsForMonth(int year, int month)
        {
            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1);

                var events = await _db.Events
                    .Where(e => e.IsActive && e.EventDate >= startDate && e.EventDate < endDate)
                    .Select(e => new {
                        id = e.Id,
                        title = e.Title,
                        start = e.EventDate.ToString("yyyy-MM-dd"),
                        color = GetEventColor(e.Title),
                        description = e.Description
                    })
                    .ToListAsync();

                return Json(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading events for month {Year}-{Month}", year, month);
                return Json(new List<object>());
            }
        }

        private string GetEventType(string title)
        {
            var lowerTitle = title.ToLower();
            if (lowerTitle.Contains("exam") || lowerTitle.Contains("test"))
                return "Exam";
            if (lowerTitle.Contains("deadline") || lowerTitle.Contains("due"))
                return "Deadline";
            if (lowerTitle.Contains("registration"))
                return "Registration";
            if (lowerTitle.Contains("holiday") || lowerTitle.Contains("break"))
                return "Holiday";
            return "Event";
        }

        private string GetEventColor(string title)
        {
            var type = GetEventType(title);
            return type switch
            {
                "Exam" => "#dc3545",
                "Deadline" => "#fd7e14",
                "Registration" => "#0d6efd",
                "Holiday" => "#6f42c1",
                _ => "#198754"
            };
        }
    }
}