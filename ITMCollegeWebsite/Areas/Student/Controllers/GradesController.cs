using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class GradesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<GradesController> _logger;

        public GradesController(AppDbContext db, UserManager<User> userManager, ILogger<GradesController> logger)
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

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code))
                    .Include(s => s.Faculty)
                    .AsNoTracking()
                    .ToListAsync();

                // Get real grades from database
                var grades = await _db.Grades
                    .Where(g => g.StudentId == currentUser.StudentId)
                    .Include(g => g.Subject)
                    .Include(g => g.GradedByFaculty)
                    .AsNoTracking()
                    .ToListAsync();

                var gradeViewModels = grades.Select(grade => 
                {
                    return new StudentGradeViewModel
                    {
                        Id = grade.Id.GetHashCode(), // Use hash of Guid as int
                        SubjectCode = grade.Subject?.Code ?? "Unknown",
                        SubjectName = grade.Subject?.Name ?? "Unknown Subject",
                        Credits = grade.Subject?.Credits ?? 0,
                        Semester = $"Semester {grade.Subject?.Semester ?? 1}",
                        Grade = grade.GradeValue,
                        GradePoints = grade.NumericGrade ?? 0,
                        FacultyName = grade.GradedByFaculty?.FullName ?? "TBA",
                        ExamDate = grade.UpdatedAtUtc ?? grade.CreatedAtUtc,
                        Status = "Final"
                    };
                }).ToList();

                // Calculate semester-wise data for charts
                var semesterData = gradeViewModels
                    .GroupBy(g => g.Semester)
                    .Select(g => new
                    {
                        Semester = g.Key,
                        GPA = CalculateSemesterGPA(g.ToList()),
                        Credits = g.Sum(x => x.Credits),
                        Subjects = g.Count()
                    })
                    .OrderBy(s => s.Semester)
                    .ToList();

                // Calculate course-wise data for charts
                var courseData = gradeViewModels
                    .Select(g => new
                    {
                        CourseCode = g.SubjectCode,
                        CourseName = g.SubjectName,
                        Grade = g.Grade,
                        GradePoints = g.GradePoints,
                        Credits = g.Credits
                    })
                    .ToList();

                var model = new StudentGradesOverviewViewModel
                {
                    StudentId = currentUser.StudentId,
                    StudentName = $"{admission.FirstName} {admission.LastName}",
                    CourseName = admission.CourseCode,
                    CurrentSemester = "Current Semester",
                    AvailableSemesters = new List<string> { "Semester 1", "Semester 2", "Semester 3", "Semester 4", "Semester 5", "Semester 6", "Semester 7", "Semester 8" },
                    Grades = gradeViewModels,
                    CGPA = CalculateCGPA(gradeViewModels),
                    TotalCredits = gradeViewModels.Sum(g => g.Credits),
                    EarnedCredits = gradeViewModels.Where(g => g.GradePoints > 0).Sum(g => g.Credits),
                    SemesterGPA = CalculateSemesterGPA(gradeViewModels.Where(g => g.Semester == "Semester 1").ToList()),
                    TotalSubjects = gradeViewModels.Count,
                    PassedSubjects = gradeViewModels.Count(g => g.GradePoints >= 2.0m),
                    SemesterData = semesterData,
                    CourseData = courseData
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading grades");
                TempData["Error"] = "Unable to load grades.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        public async Task<IActionResult> Details(Guid courseId)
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
                        .ThenInclude(s => s.Faculty)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == courseId);

                if (course == null)
                {
                    return NotFound();
                }

                // Check if student is enrolled
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId && a.CourseCode == course.Code);

                if (admission == null)
                {
                    TempData["Error"] = "You are not enrolled in this course.";
                    return RedirectToAction(nameof(Index));
                }

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                // Simulate detailed grades for enrolled subjects
                var subjectGrades = course.Subjects
                    .Where(s => enrolledSubjectCodes.Contains(s.Code))
                    .Select((subject, index) => new SubjectGradeDetailsViewModel
                    {
                        SubjectCode = subject.Code,
                        SubjectName = subject.Name,
                        Credits = subject.Credits,
                        FacultyName = subject.Faculty?.FullName ?? "TBA",
                        Assessments = new List<AssessmentGradeViewModel>
                        {
                            new AssessmentGradeViewModel
                            {
                                Type = "Midterm Exam",
                                MaxMarks = 50,
                                ObtainedMarks = 42 + (index % 8),
                                Weightage = 30,
                                Date = DateTime.UtcNow.AddDays(-45)
                            },
                            new AssessmentGradeViewModel
                            {
                                Type = "Assignment 1",
                                MaxMarks = 25,
                                ObtainedMarks = 20 + (index % 5),
                                Weightage = 15,
                                Date = DateTime.UtcNow.AddDays(-60)
                            },
                            new AssessmentGradeViewModel
                            {
                                Type = "Final Exam",
                                MaxMarks = 100,
                                ObtainedMarks = 75 + (index % 15),
                                Weightage = 55,
                                Date = DateTime.UtcNow.AddDays(-15)
                            }
                        },
                        FinalGrade = GetSimulatedGrade(index),
                        GradePoints = CalculateGradePoints(GetSimulatedGrade(index))
                    }).ToList();

                var model = new CourseGradeDetailsViewModel
                {
                    CourseCode = course.Code,
                    CourseName = course.Name,
                    StudentId = currentUser.StudentId,
                    SubjectGrades = subjectGrades,
                    OverallGPA = CalculateCGPA(subjectGrades.Select(sg => new StudentGradeViewModel
                    {
                        Grade = sg.FinalGrade,
                        Credits = sg.Credits,
                        GradePoints = sg.GradePoints
                    }).ToList())
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course grade details");
                TempData["Error"] = "Unable to load course grade details.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Transcript()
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

                var course = await _db.Courses
                    .Include(c => c.Department)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission.CourseCode);

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code))
                    .AsNoTracking()
                    .ToListAsync();

                // Group by semester for transcript
                var transcriptBySemester = subjects
                    .GroupBy(s => s.Semester)
                    .Select(g => new SemesterTranscriptViewModel
                    {
                        Semester = g.Key,
                        SemesterName = $"Semester {g.Key}",
                        Subjects = g.Select((subject, index) => new TranscriptSubjectViewModel
                        {
                            Code = subject.Code,
                            Name = subject.Name,
                            Credits = subject.Credits,
                            Grade = GetSimulatedGrade(index),
                            GradePoints = CalculateGradePoints(GetSimulatedGrade(index))
                        }).ToList()
                    })
                    .OrderBy(s => s.Semester)
                    .ToList();

                // Calculate semester GPAs
                foreach (var semester in transcriptBySemester)
                {
                    var semesterGrades = semester.Subjects.Select(s => new StudentGradeViewModel
                    {
                        Grade = s.Grade,
                        Credits = s.Credits,
                        GradePoints = s.GradePoints
                    }).ToList();
                    semester.SemesterGPA = CalculateSemesterGPA(semesterGrades);
                    semester.TotalCredits = semester.Subjects.Sum(s => s.Credits);
                    semester.EarnedCredits = semester.Subjects.Where(s => s.GradePoints > 0).Sum(s => s.Credits);
                }

                var model = new StudentTranscriptViewModel
                {
                    StudentId = admission.StudentId,
                    StudentName = $"{admission.FirstName} {admission.LastName}",
                    CourseName = course?.Name ?? admission.CourseCode,
                    DepartmentName = course?.Department?.Name ?? "Unknown",
                    AdmissionDate = admission.CreatedAtUtc,
                    SemesterRecords = transcriptBySemester,
                    OverallCGPA = CalculateCGPA(transcriptBySemester.SelectMany(s => s.Subjects).Select(sub => new StudentGradeViewModel
                    {
                        Grade = sub.Grade,
                        Credits = sub.Credits,
                        GradePoints = sub.GradePoints
                    }).ToList()),
                    TotalCreditsAttempted = transcriptBySemester.SelectMany(s => s.Subjects).Sum(s => s.Credits),
                    TotalCreditsEarned = transcriptBySemester.SelectMany(s => s.Subjects).Where(s => s.GradePoints > 0).Sum(s => s.Credits),
                    Status = admission.Status == AdmissionStatus.Enrolled ? "Current Student" : "Graduate"
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading transcript");
                TempData["Error"] = "Unable to load transcript.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> DownloadTranscript()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return NotFound();
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return NotFound();
                }

                // Generate transcript content
                var transcriptContent = $@"
OFFICIAL TRANSCRIPT
ITM College

Student ID: {admission.StudentId}
Student Name: {admission.FirstName} {admission.LastName}
Course: {admission.CourseCode}
Admission Date: {admission.CreatedAtUtc:MMMM dd, yyyy}

Academic Records:
[This would include detailed grade information in a real implementation]

Overall CGPA: 3.2
Total Credits: 120
Status: Current Student

This is an official transcript generated on {DateTime.UtcNow:MMMM dd, yyyy}
";

                var pdf = PdfGenerator.GenerateSimplePdf("Official Transcript", transcriptContent);
                return File(pdf, "application/pdf", $"Transcript_{admission.StudentId}_{DateTime.UtcNow:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating transcript PDF");
                return NotFound();
            }
        }

        public async Task<IActionResult> SemesterGrades(int semester)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code) && s.Semester == semester)
                    .Include(s => s.Faculty)
                    .AsNoTracking()
                    .ToListAsync();

                var grades = subjects.Select((subject, index) => new StudentGradeViewModel
                {
                    Id = index + 1,
                    SubjectCode = subject.Code,
                    SubjectName = subject.Name,
                    Credits = subject.Credits,
                    Semester = $"Semester {subject.Semester}",
                    Grade = GetSimulatedGrade(index),
                    GradePoints = CalculateGradePoints(GetSimulatedGrade(index)),
                    FacultyName = subject.Faculty?.FullName ?? "TBA",
                    ExamDate = DateTime.UtcNow.AddDays(-30 + (index * 5)),
                    Status = "Final"
                }).ToList();

                var model = new SemesterGradesViewModel
                {
                    Semester = semester,
                    SemesterName = $"Semester {semester}",
                    Grades = grades,
                    SemesterGPA = CalculateSemesterGPA(grades),
                    TotalCredits = grades.Sum(g => g.Credits),
                    EarnedCredits = grades.Where(g => g.GradePoints > 0).Sum(g => g.Credits)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading semester grades");
                TempData["Error"] = "Unable to load semester grades.";
                return RedirectToAction(nameof(Index));
            }
        }

        public IActionResult GPACalculator()
        {
            var model = new GPACalculatorViewModel
            {
                Subjects = new List<GPASubjectViewModel>
                {
                    new GPASubjectViewModel { SubjectName = "", Credits = 3, Grade = "" },
                    new GPASubjectViewModel { SubjectName = "", Credits = 3, Grade = "" },
                    new GPASubjectViewModel { SubjectName = "", Credits = 3, Grade = "" },
                    new GPASubjectViewModel { SubjectName = "", Credits = 3, Grade = "" }
                }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CalculateGPA(GPACalculatorViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("GPACalculator", model);
            }

            try
            {
                decimal totalGradePoints = 0;
                int totalCredits = 0;

                foreach (var subject in model.Subjects.Where(s => !string.IsNullOrWhiteSpace(s.Grade)))
                {
                    var gradePoints = CalculateGradePoints(subject.Grade);
                    totalGradePoints += gradePoints * subject.Credits;
                    totalCredits += subject.Credits;
                }

                var gpa = totalCredits > 0 ? totalGradePoints / totalCredits : 0;

                return Json(new
                {
                    success = true,
                    gpa = Math.Round(gpa, 2),
                    totalCredits = totalCredits,
                    totalGradePoints = Math.Round(totalGradePoints, 2)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating GPA");
                return Json(new { success = false, error = "Failed to calculate GPA" });
            }
        }

        public async Task<IActionResult> GradeHistory()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code))
                    .Include(s => s.Faculty)
                    .AsNoTracking()
                    .ToListAsync();

                // Simulate grade history with multiple attempts/improvements
                var gradeHistory = new List<GradeHistoryViewModel>();
                foreach (var (subject, index) in subjects.Select((s, i) => (s, i)))
                {
                    // Initial grade
                    gradeHistory.Add(new GradeHistoryViewModel
                    {
                        SubjectCode = subject.Code,
                        SubjectName = subject.Name,
                        Credits = subject.Credits,
                        Grade = GetPreviousGrade(index),
                        GradePoints = CalculateGradePoints(GetPreviousGrade(index)),
                        ExamType = "Regular",
                        ExamDate = DateTime.UtcNow.AddDays(-120 + (index * 10)),
                        FacultyName = subject.Faculty?.FullName ?? "TBA",
                        Status = "Superseded"
                    });

                    // Improved grade (if applicable)
                    if (index % 3 == 0) // Some subjects have improvement
                    {
                        gradeHistory.Add(new GradeHistoryViewModel
                        {
                            SubjectCode = subject.Code,
                            SubjectName = subject.Name,
                            Credits = subject.Credits,
                            Grade = GetSimulatedGrade(index),
                            GradePoints = CalculateGradePoints(GetSimulatedGrade(index)),
                            ExamType = "Improvement",
                            ExamDate = DateTime.UtcNow.AddDays(-30 + (index * 5)),
                            FacultyName = subject.Faculty?.FullName ?? "TBA",
                            Status = "Final"
                        });
                    }
                    else
                    {
                        gradeHistory.Add(new GradeHistoryViewModel
                        {
                            SubjectCode = subject.Code,
                            SubjectName = subject.Name,
                            Credits = subject.Credits,
                            Grade = GetSimulatedGrade(index),
                            GradePoints = CalculateGradePoints(GetSimulatedGrade(index)),
                            ExamType = "Regular",
                            ExamDate = DateTime.UtcNow.AddDays(-30 + (index * 5)),
                            FacultyName = subject.Faculty?.FullName ?? "TBA",
                            Status = "Final"
                        });
                    }
                }

                var model = gradeHistory.OrderByDescending(g => g.ExamDate).ToList();
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading grade history");
                TempData["Error"] = "Unable to load grade history.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> RequestGradeReview(int gradeId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd fetch the actual grade record
                var model = new GradeReviewRequestViewModel
                {
                    GradeId = gradeId,
                    StudentId = currentUser.StudentId,
                    SubjectCode = "CS101",
                    SubjectName = "Computer Science Fundamentals",
                    CurrentGrade = "B+",
                    ExamDate = DateTime.UtcNow.AddDays(-30),
                    ReviewDeadline = DateTime.UtcNow.AddDays(7)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading grade review form");
                TempData["Error"] = "Unable to load grade review form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitGradeReview(GradeReviewRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("RequestGradeReview", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd save the grade review request to the database
                _logger.LogInformation("Grade review request submitted for student {StudentId}, Grade ID {GradeId}",
                    currentUser.StudentId, model.GradeId);

                TempData["Success"] = "Grade review request submitted successfully. You will be notified of the outcome within 7 business days.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting grade review request");
                TempData["Error"] = "Failed to submit grade review request.";
                return View("RequestGradeReview", model);
            }
        }

        // Helper methods
        private string GetSimulatedGrade(int index)
        {
            var grades = new[] { "A+", "A", "B+", "B", "C+", "C", "D+", "D" };
            return grades[index % grades.Length];
        }

        private string GetPreviousGrade(int index)
        {
            var grades = new[] { "B", "C+", "C", "D+", "D", "C", "B+", "C+" };
            return grades[index % grades.Length];
        }

        private decimal CalculateGradePoints(string grade)
        {
            return grade switch
            {
                "A+" => 4.0m,
                "A" => 4.0m,
                "A-" => 3.7m,
                "B+" => 3.3m,
                "B" => 3.0m,
                "B-" => 2.7m,
                "C+" => 2.3m,
                "C" => 2.0m,
                "C-" => 1.7m,
                "D+" => 1.3m,
                "D" => 1.0m,
                "F" => 0.0m,
                _ => 0.0m
            };
        }

        private decimal CalculateCGPA(List<StudentGradeViewModel> grades)
        {
            if (grades.Count == 0) return 0m;

            var totalGradePoints = grades.Sum(g => g.GradePoints * g.Credits);
            var totalCredits = grades.Sum(g => g.Credits);

            return totalCredits > 0 ? Math.Round(totalGradePoints / totalCredits, 2) : 0m;
        }

        private decimal CalculateSemesterGPA(List<StudentGradeViewModel> grades)
        {
            return CalculateCGPA(grades);
        }
    }

    // ViewModels for GradesController
    public class StudentGradesOverviewViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string CurrentSemester { get; set; } = string.Empty;
        public List<string> AvailableSemesters { get; set; } = new();
        public List<StudentGradeViewModel> Grades { get; set; } = new();
        public decimal CGPA { get; set; }
        public int TotalCredits { get; set; }
        public int EarnedCredits { get; set; }
        public decimal SemesterGPA { get; set; }
        public int TotalSubjects { get; set; }
        public int PassedSubjects { get; set; }
        public List<SemesterGradeHistory> GradeHistory { get; set; } = new();
        public object SemesterData { get; set; } = new();
        public object CourseData { get; set; } = new();
    }

    public class StudentGradeViewModel
    {
        public int Id { get; set; }
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Semester { get; set; } = string.Empty;
        public string Grade { get; set; } = string.Empty;
        public decimal GradePoints { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public DateTime ExamDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class CourseGradeDetailsViewModel
    {
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public List<SubjectGradeDetailsViewModel> SubjectGrades { get; set; } = new();
        public decimal OverallGPA { get; set; }
    }

    public class SubjectGradeDetailsViewModel
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public List<AssessmentGradeViewModel> Assessments { get; set; } = new();
        public string FinalGrade { get; set; } = string.Empty;
        public decimal GradePoints { get; set; }
    }

    public class AssessmentGradeViewModel
    {
        public string Type { get; set; } = string.Empty;
        public int MaxMarks { get; set; }
        public int ObtainedMarks { get; set; }
        public int Weightage { get; set; }
        public DateTime Date { get; set; }
        public decimal Percentage => MaxMarks > 0 ? (decimal)ObtainedMarks / MaxMarks * 100 : 0;
    }

    public class StudentTranscriptViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime AdmissionDate { get; set; }
        public List<SemesterTranscriptViewModel> SemesterRecords { get; set; } = new();
        public decimal OverallCGPA { get; set; }
        public int TotalCreditsAttempted { get; set; }
        public int TotalCreditsEarned { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class SemesterTranscriptViewModel
    {
        public int Semester { get; set; }
        public string SemesterName { get; set; } = string.Empty;
        public List<TranscriptSubjectViewModel> Subjects { get; set; } = new();
        public decimal SemesterGPA { get; set; }
        public int TotalCredits { get; set; }
        public int EarnedCredits { get; set; }
    }

    public class TranscriptSubjectViewModel
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Grade { get; set; } = string.Empty;
        public decimal GradePoints { get; set; }
    }

    public class SemesterGradesViewModel
    {
        public int Semester { get; set; }
        public string SemesterName { get; set; } = string.Empty;
        public List<StudentGradeViewModel> Grades { get; set; } = new();
        public decimal SemesterGPA { get; set; }
        public int TotalCredits { get; set; }
        public int EarnedCredits { get; set; }
    }

    public class GPACalculatorViewModel
    {
        public List<GPASubjectViewModel> Subjects { get; set; } = new();
    }

    public class GPASubjectViewModel
    {
        [Required]
        public string SubjectName { get; set; } = string.Empty;

        [Required]
        [Range(1, 6)]
        public int Credits { get; set; }

        [Required]
        public string Grade { get; set; } = string.Empty;
    }

    public class GradeHistoryViewModel
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Grade { get; set; } = string.Empty;
        public decimal GradePoints { get; set; }
        public string ExamType { get; set; } = string.Empty;
        public DateTime ExamDate { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class GradeReviewRequestViewModel
    {
        public int GradeId { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string CurrentGrade { get; set; } = string.Empty;
        public DateTime ExamDate { get; set; }
        public DateTime ReviewDeadline { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string AdditionalComments { get; set; } = string.Empty;
    }

    public class SemesterGradeHistory
    {
        public string SemesterName { get; set; } = string.Empty;
        public decimal SemesterGPA { get; set; }
        public List<StudentGradeViewModel> Grades { get; set; } = new();
    }
}