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
    public class RegistrationController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<RegistrationController> _logger;

        public RegistrationController(AppDbContext db, UserManager<User> userManager, ILogger<RegistrationController> logger)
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

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                var registeredSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Include(s => s.Subject)
                    .ToListAsync();

                var totalCredits = registeredSubjects.Sum(s => s.Subject?.Credits ?? 3);
                var availableSubjects = await _db.Subjects
                    .Where(s => s.IsActive)
                    .Where(s => !registeredSubjects.Any(rs => rs.SubjectId == s.Id))
                    .CountAsync();

                var registrationData = new
                {
                    CurrentSemester = "Current Semester",
                    RegistrationPeriod = new {
                        Start = DateTime.UtcNow.AddDays(-30),
                        End = DateTime.UtcNow.AddDays(30),
                        IsOpen = true
                    },
                    RegisteredCredits = totalCredits,
                    MaxCredits = 24,
                    RegisteredCourses = registeredSubjects.Count,
                    AvailableCourses = availableSubjects,
                    WaitlistCourses = 0,
                    QuickStats = new
                    {
                        CompletedCourses = registeredSubjects.Count,
                        CurrentGPA = admission?.MeritScore ?? 0,
                        TotalCredits = totalCredits,
                        RequiredCredits = 120
                    },
                    ImportantDates = new[]
                    {
                        new { Date = DateTime.UtcNow.AddDays(30), Event = "Registration Period Ends", Type = "deadline" },
                        new { Date = DateTime.UtcNow.AddDays(60), Event = "Semester Begins", Type = "info" },
                        new { Date = DateTime.UtcNow.AddDays(75), Event = "Add/Drop Period Ends", Type = "warning" }
                    }
                };

                ViewBag.RegistrationData = registrationData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading registration overview for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load registration information at this time.";
                ViewBag.RegistrationData = new { RegisteredCourses = 0, AvailableCourses = 0 };
                return View();
            }
        }

        public async Task<IActionResult> AvailableCourses()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var registeredSubjectIds = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Select(s => s.SubjectId)
                    .ToListAsync();

                var availableCourses = await _db.Subjects
                    .Where(s => s.IsActive && !registeredSubjectIds.Contains(s.Id))
                    .Include(s => s.Course)
                        .ThenInclude(c => c.Department)
                    .Select(s => new {
                        Id = s.Id,
                        Code = s.Code,
                        Title = s.Name,
                        Credits = s.Credits,
                        CourseCode = s.Course != null ? s.Course.Code : "Unknown",
                        DepartmentName = s.Course != null && s.Course.Department != null ? s.Course.Department.Name : "Unknown",
                        Prerequisites = s.Prerequisites ?? "",
                        IsRegistered = false,
                        IsWaitlisted = false,
                        CanRegister = true,
                        Fee = s.AdditionalFee
                    })
                    .Take(50)
                    .ToListAsync();

                ViewBag.AvailableCourses = availableCourses;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading available courses for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load available courses at this time.";
                ViewBag.AvailableCourses = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> RegisteredCourses()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var registeredCourses = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Include(s => s.Subject)
                        .ThenInclude(sub => sub.Course)
                            .ThenInclude(c => c.Department)
                    .Select(s => new {
                        Id = s.Id,
                        SubjectId = s.SubjectId,
                        Code = s.Subject != null ? s.Subject.Code : "Unknown",
                        Title = s.Subject != null ? s.Subject.Name : "Unknown",
                        Credits = s.Subject != null ? s.Subject.Credits : 3,
                        CourseCode = s.Subject != null && s.Subject.Course != null ? s.Subject.Course.Code : "Unknown",
                        DepartmentName = s.Subject != null && s.Subject.Course != null && s.Subject.Course.Department != null ? s.Subject.Course.Department.Name : "Unknown",
                        RegistrationDate = s.CreatedAtUtc,
                        CanDrop = true,
                        Fee = s.Subject != null ? s.Subject.AdditionalFee : 0
                    })
                    .ToListAsync();

                var totalCredits = registeredCourses.Sum(c => c.Credits);
                var totalFee = registeredCourses.Sum(c => c.Fee);

                ViewBag.RegisteredCourses = registeredCourses;
                ViewBag.TotalCredits = totalCredits;
                ViewBag.TotalFee = totalFee;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading registered courses for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load registered courses at this time.";
                ViewBag.RegisteredCourses = new List<object>();
                ViewBag.TotalCredits = 0;
                ViewBag.TotalFee = 0;
                return View();
            }
        }

        public async Task<IActionResult> CourseDetails(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var subject = await _db.Subjects
                    .Include(s => s.Course)
                        .ThenInclude(c => c.Department)
                    .FirstOrDefaultAsync(s => s.Id == subjectId);

                if (subject == null)
                {
                    ViewBag.ErrorMessage = "Subject not found.";
                    return View();
                }

                var isRegistered = await _db.AdmissionSubjects
                    .AnyAsync(s => s.StudentId == currentUser.StudentId && s.SubjectId == subjectId);

                var courseDetails = new
                {
                    Id = subject.Id,
                    Code = subject.Code,
                    Title = subject.Name,
                    Description = subject.Description ?? "No description available",
                    Credits = subject.Credits,
                    Prerequisites = subject.Prerequisites ?? "None",
                    CourseCode = subject.Course?.Code ?? "Unknown",
                    CourseName = subject.Course?.Name ?? "Unknown",
                    DepartmentName = subject.Course?.Department?.Name ?? "Unknown",
                    IsActive = subject.IsActive,
                    IsRegistered = isRegistered,
                    Fee = subject.AdditionalFee
                };

                ViewBag.CourseDetails = courseDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course details for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load course details at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Register(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                    return Json(new { success = false, message = "User not authenticated" });

                var subject = await _db.Subjects
                    .FirstOrDefaultAsync(s => s.Id == subjectId && s.IsActive);

                if (subject == null)
                    return Json(new { success = false, message = "Subject not found" });

                var existingRegistration = await _db.AdmissionSubjects
                    .FirstOrDefaultAsync(s => s.StudentId == currentUser.StudentId && s.SubjectId == subjectId);

                if (existingRegistration != null)
                    return Json(new { success = false, message = "Already registered for this subject" });

                var admissionSubject = new AdmissionSubject
                {
                    StudentId = currentUser.StudentId,
                    SubjectId = subjectId,
                    SubjectCode = subject.Code
                };

                _db.AdmissionSubjects.Add(admissionSubject);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Student {StudentId} registered for subject {SubjectId}", currentUser.StudentId, subjectId);

                return Json(new { success = true, message = "Successfully registered for the course" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering for subject {SubjectId}", subjectId);
                return Json(new { success = false, message = "Failed to register for the course" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Drop(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                    return Json(new { success = false, message = "User not authenticated" });

                var registration = await _db.AdmissionSubjects
                    .FirstOrDefaultAsync(s => s.StudentId == currentUser.StudentId && s.SubjectId == subjectId);

                if (registration == null)
                    return Json(new { success = false, message = "Not registered for this subject" });

                _db.AdmissionSubjects.Remove(registration);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Student {StudentId} dropped subject {SubjectId}", currentUser.StudentId, subjectId);

                return Json(new { success = true, message = "Successfully dropped the course" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dropping subject {SubjectId}", subjectId);
                return Json(new { success = false, message = "Failed to drop the course" });
            }
        }

        public async Task<IActionResult> Schedule()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var registeredSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Include(s => s.Subject)
                        .ThenInclude(sub => sub.Course)
                    .Select(s => new {
                        SubjectCode = s.Subject != null ? s.Subject.Code : "Unknown",
                        SubjectName = s.Subject != null ? s.Subject.Name : "Unknown",
                        CourseCode = s.Subject != null && s.Subject.Course != null ? s.Subject.Course.Code : "Unknown",
                        Credits = s.Subject != null ? s.Subject.Credits : 3,
                        Schedule = "Schedule not available"
                    })
                    .ToListAsync();

                ViewBag.Schedule = registeredSubjects;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading schedule for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load schedule at this time.";
                ViewBag.Schedule = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Transcript()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                var subjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Include(s => s.Subject)
                        .ThenInclude(sub => sub.Course)
                    .Select(s => new {
                        SubjectCode = s.Subject != null ? s.Subject.Code : "Unknown",
                        SubjectName = s.Subject != null ? s.Subject.Name : "Unknown",
                        Credits = s.Subject != null ? s.Subject.Credits : 3,
                        Grade = "In Progress",
                        Semester = "Current"
                    })
                    .ToListAsync();

                var transcript = new
                {
                    StudentId = currentUser.StudentId,
                    StudentName = $"{admission?.FirstName} {admission?.LastName}",
                    CourseCode = admission?.CourseCode ?? "Unknown",
                    TotalCredits = subjects.Sum(s => s.Credits),
                    CGPA = admission?.MeritScore ?? 0,
                    Subjects = subjects
                };

                ViewBag.Transcript = transcript;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading transcript for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load transcript at this time.";
                return View();
            }
        }
    }
}