using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db) { _db = db; }
        
        public async Task<IActionResult> Index()
        {
            // Get current user's student ID
            var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
            if (currentUser?.StudentId != null)
            {
                // Get student stats
                var studentId = currentUser.StudentId;
                
                // Get current semester GPA
                var currentSemesterGrades = await _db.Grades
                    .Where(g => g.StudentId == studentId && g.Semester == 1)
                    .ToListAsync();
                
                var currentGPA = currentSemesterGrades.Any() 
                    ? (double)currentSemesterGrades.Average(g => g.NumericGrade ?? 0) 
                    : 0.0;
                
                // Get enrolled courses count
                var enrolledCourses = await _db.Enrollments
                    .Where(e => e.StudentId == studentId && e.Semester == 1)
                    .CountAsync();
                
                // Get pending assignments count
                var pendingAssignments = await _db.Assignments
                    .Where(a => a.DueDate > DateTime.Now && a.Status == AssignmentStatus.Pending)
                    .CountAsync();
                
                // Get attendance percentage (mock data for now)
                var attendancePercentage = 95; // This would come from attendance records
                
                // Get recent assignments
                var recentAssignments = await _db.Assignments
                    .Where(a => a.DueDate > DateTime.Now.AddDays(-7))
                    .OrderByDescending(a => a.DueDate)
                    .Take(3)
                    .ToListAsync();
                
                ViewBag.CurrentGPA = currentGPA.ToString("F1");
                ViewBag.EnrolledCourses = enrolledCourses;
                ViewBag.PendingAssignments = pendingAssignments;
                ViewBag.AttendancePercentage = attendancePercentage;
                ViewBag.RecentAssignments = recentAssignments;
            }
            
            return View();
        }
    }
}


