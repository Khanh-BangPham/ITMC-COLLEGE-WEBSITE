using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class CoursesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<CoursesController> _logger;
        private readonly IWebHostEnvironment _environment;

        public CoursesController(AppDbContext db, UserManager<User> userManager, ILogger<CoursesController> logger, IWebHostEnvironment environment)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var enrolledCourse = await _db.Courses
                    .Include(c => c.Department)
                    .Include(c => c.Subjects)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission.CourseCode);

                if (enrolledCourse == null)
                {
                    ViewBag.ErrorMessage = "No course enrollment found.";
                    return View(new List<StudentCourseViewModel>());
                }

                // Get enrolled subjects for this student
                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var courses = new List<StudentCourseViewModel>
                {
                    new StudentCourseViewModel
                    {
                        Id = enrolledCourse.Id.GetHashCode(),
                        CourseId = enrolledCourse.Id.GetHashCode(),
                        Code = enrolledCourse.Code,
                        Name = enrolledCourse.Name,
                        CourseName = enrolledCourse.Name,
                        CourseCode = enrolledCourse.Code,
                        Description = enrolledCourse.Description ?? "",
                        DepartmentName = enrolledCourse.Department?.Name ?? "Unknown",
                        Duration = enrolledCourse.DurationMonths,
                        Fee = enrolledCourse.Fee,
                        Semester = "Fall 2024", // Current semester
                        Status = "Enrolled",
                        EnrollmentDate = admission.CreatedAtUtc,
                        ImageUrl = enrolledCourse.ThumbnailPath,
                        IsActive = true,
                        Subjects = enrolledCourse.Subjects.Where(s => enrolledSubjectCodes.Contains(s.Code))
                            .Select(s => new SubjectViewModel
                            {
                                SubjectId = s.Id.GetHashCode(),
                                SubjectCode = s.Code,
                                SubjectName = s.Name,
                                Credits = s.Credits,
                                Type = s.Type.ToString(),
                                TeacherName = s.Faculty?.FullName ?? "TBA",
                                Status = "In Progress"
                            }).ToList()
                    }
                };

                ViewBag.StudentId = currentUser.StudentId;
                ViewBag.AvailableSubjects = enrolledCourse.Subjects
                    .Where(s => !enrolledSubjectCodes.Contains(s.Code))
                    .ToList();
                
                // Get upcoming deadlines
                var upcomingDeadlines = await _db.Assignments
                    .Where(a => a.DueDate > DateTime.Now && a.DueDate <= DateTime.Now.AddDays(30))
                    .OrderBy(a => a.DueDate)
                    .Take(4)
                    .ToListAsync();
                
                ViewBag.UpcomingDeadlines = upcomingDeadlines;

                return View(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading courses");
                TempData["Error"] = "Unable to load courses.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .Include(c => c.Department)
                    .Include(c => c.Subjects)
                        .ThenInclude(s => s.Faculty)
                    .Include(c => c.Classes)
                        .ThenInclude(cs => cs.Teacher)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (course == null)
                {
                    return NotFound();
                }

                // Check if student is enrolled in this course
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                // Get enrolled subjects
                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var model = new CourseDetailsViewModel
                {
                    Id = course.Id,
                    Code = course.Code,
                    Name = course.Name,
                    Description = course.Description,
                    DepartmentName = course.Department?.Name ?? "Unknown",
                    DurationMonths = course.DurationMonths,
                    Fee = course.Fee,
                    ThumbnailPath = course.ThumbnailPath,
                    IsEnrolled = true,
                    EnrollmentDate = admission.CreatedAtUtc,
                    Subjects = course.Subjects.Select(s => new SubjectDetailsViewModel
                    {
                        Id = s.Id,
                        Code = s.Code,
                        Name = s.Name,
                        Description = s.Description,
                        Type = s.Type.ToString(),
                        Credits = s.Credits,
                        Semester = s.Semester,
                        Prerequisites = s.Prerequisites,
                        AdditionalFee = s.AdditionalFee,
                        FacultyName = s.Faculty?.FullName ?? "TBA",
                        IsEnrolled = enrolledSubjectCodes.Contains(s.Code)
                    }).ToList(),
                    Classes = course.Classes.Select(cs => new ClassSectionViewModel
                    {
                        Id = cs.Id,
                        Section = cs.Section,
                        Capacity = cs.Capacity,
                        TeacherName = cs.Teacher?.FullName ?? "TBA"
                    }).ToList()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course details");
                TempData["Error"] = "Unable to load course details.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Materials(Guid courseId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .Include(c => c.Subjects)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                if (course == null)
                {
                    return NotFound();
                }

                // Check enrollment
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                var materials = new List<CourseMaterialViewModel>();

                // In a real implementation, you'd have a CourseMaterials table
                // For now, we'll simulate some materials
                var materialsPath = Path.Combine(_environment.WebRootPath, "course-materials", course.Code);
                if (Directory.Exists(materialsPath))
                {
                    var files = Directory.GetFiles(materialsPath, "*.*", SearchOption.AllDirectories);
                    materials = files.Select(f => new CourseMaterialViewModel
                    {
                        Id = Path.GetFileName(f).GetHashCode(),
                        Name = Path.GetFileName(f),
                        Type = Path.GetExtension(f).TrimStart('.').ToUpper(),
                        Size = new FileInfo(f).Length,
                        UploadDate = System.IO.File.GetCreationTime(f),
                        Subject = "General", // Would be determined from folder structure
                        Description = $"Course material for {course.Name}",
                        FilePath = Path.GetRelativePath(_environment.WebRootPath, f).Replace('\\', '/')
                    }).ToList();
                }

                ViewBag.CourseName = course.Name;
                ViewBag.CourseCode = course.Code;
                return View(materials);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course materials");
                TempData["Error"] = "Unable to load course materials.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Assignments(Guid courseId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                if (course == null)
                {
                    return NotFound();
                }

                // Check enrollment
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                // Get real assignments from database
                var assignments = await _db.Assignments
                    .Where(a => course.Subjects.Select(s => s.Id).Contains(a.SubjectId))
                    .Include(a => a.Subject)
                    .Include(a => a.Submissions.Where(s => s.StudentId == currentUser.Id))
                    .OrderByDescending(a => a.DueDate)
                    .Select(a => new AssignmentViewModel
                    {
                        Id = a.Id.GetHashCode(),
                        Title = a.Title,
                        Description = a.Description ?? "",
                        Subject = a.Subject!.Name,
                        DueDate = a.DueDate,
                        MaxMarks = a.MaxPoints,
                        Status = a.Submissions.Any() ? "Submitted" : "Pending",
                        SubmissionDate = a.Submissions.FirstOrDefault() != null ? a.Submissions.FirstOrDefault().SubmissionDate : (DateTime?)null,
                        MarksObtained = a.Submissions.FirstOrDefault() != null ? a.Submissions.FirstOrDefault().Grade : (int?)null
                    })
                    .ToListAsync();

                ViewBag.CourseName = course.Name;
                ViewBag.CourseCode = course.Code;
                return View(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments");
                TempData["Error"] = "Unable to load assignments.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> JoinClass(Guid courseId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                if (course == null)
                {
                    return NotFound();
                }

                // Check enrollment
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                // In a real implementation, this would integrate with a virtual classroom system
                _logger.LogInformation("Student {StudentId} joined virtual class for course {CourseCode}",
                    currentUser.StudentId, course.Code);

                TempData["Success"] = $"Joined virtual class for {course.Name}";
                return RedirectToAction(nameof(Details), new { id = courseId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining virtual class");
                TempData["Error"] = "Unable to join virtual class.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> DownloadMaterial(string fileName, string courseCode)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return NotFound();
                }

                // Check if student is enrolled in the course
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == courseCode);

                if (admission == null)
                {
                    return Forbid();
                }

                var filePath = Path.Combine(_environment.WebRootPath, "course-materials", courseCode, fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound();
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var contentType = GetContentType(fileName);

                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading material: {FileName}", fileName);
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterSubject(string subjectCode)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Check if subject exists and is available
                var subject = await _db.Subjects
                    .Include(s => s.Course)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Code == subjectCode);

                if (subject == null)
                {
                    TempData["Error"] = "Subject not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if student is enrolled in the course
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == subject.Course!.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if already registered for this subject
                var existingRegistration = await _db.AdmissionSubjects
                    .FirstOrDefaultAsync(s => s.StudentId == currentUser.StudentId && s.SubjectCode == subjectCode);

                if (existingRegistration != null)
                {
                    TempData["Error"] = "You are already registered for this subject.";
                    return RedirectToAction(nameof(Index));
                }

                // Register for subject
                var admissionSubject = new AdmissionSubject
                {
                    StudentId = currentUser.StudentId,
                    SubjectCode = subjectCode,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _db.AdmissionSubjects.Add(admissionSubject);
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Successfully registered for {subject.Name}";
                return RedirectToAction(nameof(Details), new { id = subject.CourseId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering for subject");
                TempData["Error"] = "Failed to register for subject.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DropSubject(string subjectCode)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admissionSubject = await _db.AdmissionSubjects
                    .FirstOrDefaultAsync(s => s.StudentId == currentUser.StudentId && s.SubjectCode == subjectCode);

                if (admissionSubject == null)
                {
                    TempData["Error"] = "You are not registered for this subject.";
                    return RedirectToAction(nameof(Index));
                }

                _db.AdmissionSubjects.Remove(admissionSubject);
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Successfully dropped {subjectCode}";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dropping subject");
                TempData["Error"] = "Failed to drop subject.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Progress(Guid courseId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .Include(c => c.Subjects)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                if (course == null)
                {
                    return NotFound();
                }

                // Check enrollment
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                // Get enrolled subjects
                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var model = new CourseProgressViewModel
                {
                    CourseId = course.Id,
                    CourseName = course.Name,
                    CourseCode = course.Code,
                    TotalSubjects = course.Subjects.Count,
                    EnrolledSubjects = enrolledSubjects.Count,
                    CompletedSubjects = 0, // This would come from grades
                    TotalCredits = course.Subjects.Sum(s => s.Credits),
                    EarnedCredits = enrolledSubjects.Count * 3, // Simplified calculation
                    CGPA = 3.2m, // This would come from actual grades
                    AttendanceRate = 85.5m, // This would come from attendance tracking
                    OverallProgress = enrolledSubjects.Count > 0 ? (decimal)enrolledSubjects.Count / course.Subjects.Count * 100 : 0
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course progress");
                TempData["Error"] = "Unable to load course progress.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Schedule()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Get timetable entries for enrolled course
                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode)
                    .AsNoTracking()
                    .ToListAsync();

                var scheduleItems = timetableEntries.Select(t => new ScheduleItemViewModel
                {
                    Id = t.Id,
                    Day = t.Day.ToString(),
                    StartTime = t.StartTime,
                    EndTime = t.EndTime,
                    Subject = t.SubjectCode ?? "General",
                    Room = t.Room ?? "TBA",
                    Teacher = t.ClassSection?.Teacher?.FullName ?? "TBA",
                    Section = t.ClassSection?.Section ?? "General"
                }).ToList();

                ViewBag.CourseName = admission.CourseCode;
                return View(scheduleItems);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading schedule");
                TempData["Error"] = "Unable to load schedule.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".ppt" => "application/vnd.ms-powerpoint",
                ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".txt" => "text/plain",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => "application/octet-stream"
            };
        }
    }


    public class CourseDetailsViewModel
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int DurationMonths { get; set; }
        public decimal Fee { get; set; }
        public string? ThumbnailPath { get; set; }
        public bool IsEnrolled { get; set; }
        public DateTime EnrollmentDate { get; set; }
        public List<SubjectDetailsViewModel> Subjects { get; set; } = new();
        public List<ClassSectionViewModel> Classes { get; set; } = new();
    }

    public class SubjectDetailsViewModel
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Type { get; set; } = string.Empty;
        public int Credits { get; set; }
        public int Semester { get; set; }
        public string? Prerequisites { get; set; }
        public decimal AdditionalFee { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public bool IsEnrolled { get; set; }
    }

    public class ClassSectionViewModel
    {
        public Guid Id { get; set; }
        public string Section { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string TeacherName { get; set; } = string.Empty;
    }

    public class CourseMaterialViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime UploadDate { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string SizeFormatted => FormatFileSize(Size);

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024:F1} KB";
            return $"{bytes / (1024 * 1024):F1} MB";
        }
    }

    public class AssignmentViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public int MaxMarks { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? SubmissionDate { get; set; }
        public int? MarksObtained { get; set; }
        public bool IsOverdue => DueDate < DateTime.UtcNow && Status != "Submitted";
    }

    public class CourseProgressViewModel
    {
        public Guid CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public int TotalSubjects { get; set; }
        public int EnrolledSubjects { get; set; }
        public int CompletedSubjects { get; set; }
        public int TotalCredits { get; set; }
        public int EarnedCredits { get; set; }
        public decimal CGPA { get; set; }
        public decimal AttendanceRate { get; set; }
        public decimal OverallProgress { get; set; }
    }

    public class ScheduleItemViewModel
    {
        public Guid Id { get; set; }
        public string Day { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string Teacher { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
    }
}