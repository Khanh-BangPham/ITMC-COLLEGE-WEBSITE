using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class StudentsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<StudentsController> _logger;

        public StudentsController(AppDbContext db, UserManager<User> userManager, ILogger<StudentsController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? search, string? course, string? status, Guid? departmentId)
        {
            var query = _db.Users.AsQueryable();

            // Get only students (users with Student role)
            var studentIds = await _userManager.GetUsersInRoleAsync("Student");
            var studentUserIds = studentIds.Select(s => s.Id);
            query = query.Where(u => studentUserIds.Contains(u.Id));

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.FirstName.Contains(search) ||
                                        u.LastName.Contains(search) ||
                                        u.Email.Contains(search) ||
                                        u.UserName.Contains(search));
            }

            if (!string.IsNullOrEmpty(course))
            {
                var admissions = _db.Admissions.Where(a => a.CourseCode == course).Select(a => a.Email);
                query = query.Where(u => admissions.Contains(u.Email));
            }

            if (!string.IsNullOrEmpty(status))
            {
                // Filter by enrollment status
                if (status == "active")
                    query = query.Where(u => u.IsActive);
                else if (status == "inactive")
                    query = query.Where(u => !u.IsActive);
            }

            if (departmentId.HasValue)
            {
                // Filter by department through course enrollment
                var departmentCourses = _db.Courses.Where(c => c.DepartmentId == departmentId.Value).Select(c => c.Code);
                var departmentAdmissions = _db.Admissions.Where(a => departmentCourses.Contains(a.CourseCode)).Select(a => a.Email);
                query = query.Where(u => departmentAdmissions.Contains(u.Email));

                // Get department name for display
                var department = await _db.Departments.FindAsync(departmentId.Value);
                ViewBag.DepartmentName = department?.Name;
            }

            var students = await query.OrderBy(u => u.LastName).ToListAsync();

            // Get additional data for each student
            var studentsWithData = new List<StudentWithDataViewModel>();
            foreach (var student in students)
            {
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                var payments = await _db.Payments.Where(p => p.Email == student.Email).ToListAsync();

                studentsWithData.Add(new StudentWithDataViewModel
                {
                    Student = student,
                    Admission = admission,
                    TotalPayments = payments.Sum(p => p.Amount),
                    LastPayment = payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault()
                });
            }

            ViewBag.Search = search;
            ViewBag.Course = course;
            ViewBag.Status = status;
            ViewBag.DepartmentId = departmentId;
            ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name");

            return View(studentsWithData);
        }

        public async Task<IActionResult> Details(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
            var payments = await _db.Payments.Where(p => p.Email == student.Email).OrderByDescending(p => p.CreatedAt).ToListAsync();
            var course = admission != null ? await _db.Courses.FirstOrDefaultAsync(c => c.Code == admission.CourseCode) : null;

            ViewBag.StudentId = id;
            ViewBag.Student = student;
            ViewBag.Admission = admission;
            ViewBag.Payments = payments;
            ViewBag.Course = course;
            ViewBag.TotalPayments = payments.Sum(p => p.Amount);

            // Personal Information
            ViewBag.FullName = $"{student.FirstName} {student.LastName}";
            ViewBag.Email = student.Email;
            ViewBag.Phone = student.PhoneNumber ?? "Not provided";
            ViewBag.DateOfBirth = "Not provided"; // User model doesn't have DOB
            ViewBag.Gender = "Not specified"; // User model doesn't have Gender
            ViewBag.Nationality = "Not specified"; // User model doesn't have Nationality

            // Address Information (User model doesn't have address fields)
            ViewBag.StreetAddress = "Not provided";
            ViewBag.City = "Not provided";
            ViewBag.State = "Not provided";
            ViewBag.ZipCode = "Not provided";
            ViewBag.Country = "Not provided";

            // Academic Information
            ViewBag.Program = course?.Name ?? "Not enrolled";
            ViewBag.Department = course?.DepartmentId.ToString() ?? "N/A";
            ViewBag.AcademicYear = "Not specified";
            ViewBag.EnrollmentStatus = student.IsActive ? "Active" : "Inactive";
            ViewBag.GPA = "N/A"; // Would need grades calculation
            ViewBag.TotalCredits = "N/A"; // Would need enrollment data

            // Emergency Contact (User model doesn't have emergency contact fields)
            ViewBag.EmergencyContactName = "Not provided";
            ViewBag.EmergencyRelationship = "Not specified";
            ViewBag.EmergencyPhone = "Not provided";
            ViewBag.EmergencyEmail = "Not provided";

            // Additional Academic Information
            ViewBag.AdmissionDate = admission?.ApplicationDate.ToString("MMMM dd, yyyy") ?? "Not available";
            ViewBag.ExpectedGraduation = "Not specified";
            ViewBag.Advisor = "Not assigned";

            return View();
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name");
            return View(new User());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User model, string courseCode, string password)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name");
                return View(model);
            }

            try
            {
                // Create user account
                model.UserName = model.Email;
                model.EmailConfirmed = true;
                model.IsActive = true;

                var result = await _userManager.CreateAsync(model, password);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                        ModelState.AddModelError("", error.Description);

                    ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name");
                    return View(model);
                }

                // Add to Student role
                await _userManager.AddToRoleAsync(model, "Student");

                // Create admission record
                var admission = new Admission
                {
                    StudentId = Guid.NewGuid().ToString(),
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Phone = model.PhoneNumber ?? "",
                    CourseCode = courseCode,
                    Status = AdmissionStatus.Enrolled,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _db.Admissions.Add(admission);
                await _db.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating student");
                ModelState.AddModelError("", "An error occurred while creating the student.");
                ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Export(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
            var payments = await _db.Payments.Where(p => p.Email == student.Email).ToListAsync();

            var exportData = new
            {
                Student = student,
                Admission = admission,
                Payments = payments,
                ExportDate = DateTime.Now
            };

            var json = System.Text.Json.JsonSerializer.Serialize(exportData, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            return File(bytes, "application/json", $"Student_{student.FirstName}_{student.LastName}_Export.json");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            student.IsActive = false;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Student {student.FirstName} {student.LastName} has been deactivated";
            return Redirect("/Admin/Students");
        }

        [HttpGet]
        public async Task<IActionResult> Grades(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            ViewBag.Student = student;
            ViewBag.StudentId = id;

            // Get real grades data from database
            var grades = await _db.Grades
                .Where(g => g.StudentId == id)
                .Include(g => g.Subject)
                .Include(g => g.Assignment)
                .OrderByDescending(g => g.GradedDate)
                .Select(g => new {
                    Course = g.Subject!.Code,
                    Name = g.Subject.Name,
                    Grade = g.GradeValue,
                    Credits = 3 // This would come from subject credits
                })
                .ToListAsync();

            return View(grades);
        }

        [HttpGet]
        public async Task<IActionResult> Attendance(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            ViewBag.Student = student;
            ViewBag.StudentId = id;

            // Get real attendance data from database
            var attendanceSummary = await _db.Attendances
                .Where(a => a.StudentId == id)
                .Include(a => a.Subject)
                .GroupBy(a => new { a.SubjectId, a.Subject!.Code, a.Subject.Name })
                .Select(g => new {
                    Course = g.Key.Code,
                    Present = g.Count(a => a.Status == AttendanceStatus.Present),
                    Total = g.Count(),
                    Percentage = (decimal)g.Count(a => a.Status == AttendanceStatus.Present) / g.Count() * 100
                })
                .ToListAsync();

            return View(attendanceSummary);
        }

        [HttpGet]
        public async Task<IActionResult> Financial(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            var payments = await _db.Payments.Where(p => p.Email == student.Email).ToListAsync();

            ViewBag.Student = student;
            ViewBag.StudentId = id;
            ViewBag.TotalPaid = payments.Sum(p => p.Amount);

            return View(payments);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            var isStudent = await _userManager.IsInRoleAsync(student, "Student");
            if (!isStudent) return NotFound();

            var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);

            ViewBag.StudentId = id;
            ViewBag.Admission = admission;
            ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name", admission?.CourseCode);

            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, User model, string courseCode)
        {
            if (id != model.Id) return BadRequest();

            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            if (!ModelState.IsValid)
            {
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                ViewBag.StudentId = id;
                ViewBag.Admission = admission;
                ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name", courseCode);
                return View(model);
            }

            try
            {
                // Update user
                student.FirstName = model.FirstName;
                student.LastName = model.LastName;
                student.Email = model.Email;
                student.UserName = model.Email;
                student.PhoneNumber = model.PhoneNumber;
                student.IsActive = model.IsActive;

                await _userManager.UpdateAsync(student);

                // Update admission record
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                if (admission != null)
                {
                    admission.FirstName = model.FirstName;
                    admission.LastName = model.LastName;
                    admission.Email = model.Email;
                    admission.Phone = model.PhoneNumber ?? "";
                    admission.CourseCode = courseCode;
                    _db.Admissions.Update(admission);
                    await _db.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating student {StudentId}", id);
                ModelState.AddModelError("", "An error occurred while updating the student.");

                var admissionData = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                ViewBag.StudentId = id;
                ViewBag.Admission = admissionData;
                ViewBag.Courses = new SelectList(await _db.Courses.OrderBy(c => c.Name).ToListAsync(), "Code", "Name", courseCode);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            try
            {
                // Deactivate instead of delete to preserve data integrity
                student.IsActive = false;
                await _userManager.UpdateAsync(student);

                // Update admission status
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                if (admission != null)
                {
                    admission.Status = AdmissionStatus.Rejected;
                    _db.Admissions.Update(admission);
                    await _db.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating student {StudentId}", id);
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Export()
        {
            try
            {
                var studentIds = await _userManager.GetUsersInRoleAsync("Student");
                var students = await _db.Users
                    .Where(u => studentIds.Select(s => s.Id).Contains(u.Id))
                    .OrderBy(u => u.LastName)
                    .ToListAsync();

                var data = new List<(string header, string value)[]>();

                foreach (var student in students)
                {
                    var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.Email == student.Email);
                    var payments = await _db.Payments.Where(p => p.Email == student.Email).ToListAsync();

                    data.Add(new (string header, string value)[]
                    {
                        ("Student ID", admission?.StudentId ?? "N/A"),
                        ("First Name", student.FirstName),
                        ("Last Name", student.LastName),
                        ("Email", student.Email),
                        ("Phone", student.PhoneNumber ?? ""),
                        ("Course", admission?.CourseCode ?? "N/A"),
                        ("Status", student.IsActive ? "Active" : "Inactive"),
                        ("Total Payments", payments.Sum(p => p.Amount).ToString("C")),
                        ("Enrollment Date", admission?.CreatedAtUtc.ToString("yyyy-MM-dd") ?? "N/A")
                    });
                }

                var bytes = ExcelExporter.Export("Students", data);
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Students_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting students");
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string newPassword)
        {
            var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (student == null) return NotFound();

            try
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(student);
                var result = await _userManager.ResetPasswordAsync(student, token, newPassword);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Password reset successfully" });
                }
                else
                {
                    return Json(new { success = false, message = string.Join(", ", result.Errors.Select(e => e.Description)) });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for student {StudentId}", id);
                return Json(new { success = false, message = "An error occurred while resetting password" });
            }
        }
    }
}