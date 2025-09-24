using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;
        public DashboardController(AppDbContext db) { _db = db; }
        public async Task<IActionResult> Index(string? studentId)
        {
            // If studentId is not provided, try to get from current user
            if (string.IsNullOrWhiteSpace(studentId))
            {
                var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
                if (currentUser != null && !string.IsNullOrWhiteSpace(currentUser.StudentId))
                {
                    studentId = currentUser.StudentId;
                }
                else
                {
                    ViewBag.Error = "Student ID not found. Please contact support.";
                    return View();
                }
            }

            ViewBag.Admission = await _db.Admissions.AsNoTracking().FirstOrDefaultAsync(a => a.StudentId == studentId);
            ViewBag.Payments = await _db.Payments.AsNoTracking().Where(p => p.StudentId == studentId).OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
            ViewBag.Timetable = await _db.TimetableEntries.AsNoTracking().OrderBy(t => t.Day).ThenBy(t => t.StartTime).Take(5).ToListAsync();
            
            // Get dashboard stats
            var enrolledSubjects = await _db.Enrollments
                .Where(e => e.StudentId == studentId && e.Semester == 1)
                .CountAsync();
            
            var gradesQuery = _db.Grades
                .Where(g => g.StudentId == studentId && g.Semester == 1 && g.NumericGrade.HasValue);
            
            var currentGPA = await gradesQuery.AnyAsync() 
                ? await gradesQuery.AverageAsync(g => g.NumericGrade!.Value)
                : 0m;
            
            var pendingAssignments = await _db.Assignments
                .Where(a => a.DueDate > DateTime.Now && a.Status == AssignmentStatus.Pending)
                .CountAsync();
            
            var attendanceRate = 85; // Mock data - would come from attendance records
            
            // Get recent activities
            var recentActivities = new List<dynamic>
            {
                new { Type = "Assignment", Title = "Assignment Submitted", Description = "Web Development Project - Phase 2", Time = "2 hours ago", Icon = "fas fa-check", Color = "success" },
                new { Type = "Grade", Title = "Grade Received", Description = "Data Structures Quiz: A+ (95/100)", Time = "1 day ago", Icon = "fas fa-star", Color = "primary" },
                new { Type = "Class", Title = "Class Attended", Description = "Machine Learning - Lecture 15", Time = "2 days ago", Icon = "fas fa-calendar", Color = "info" },
                new { Type = "Payment", Title = "Payment Processed", Description = "Semester Fee - $6,000", Time = "1 week ago", Icon = "fas fa-credit-card", Color = "warning" }
            };
            
            // Get current grades
            var currentGrades = await _db.Grades
                .Where(g => g.StudentId == studentId && g.Semester == 1 && g.Subject != null)
                .Select(g => new { CourseName = g.Subject!.Name, Grade = g.GradeValue })
                .Take(5)
                .ToListAsync();
            
            ViewBag.EnrolledSubjects = enrolledSubjects;
            ViewBag.CurrentGPA = currentGPA.ToString("F1");
            ViewBag.PendingAssignments = pendingAssignments;
            ViewBag.AttendanceRate = attendanceRate;
            ViewBag.RecentActivities = recentActivities;
            ViewBag.CurrentGrades = currentGrades;
            
            return View();
        }
    }
}


