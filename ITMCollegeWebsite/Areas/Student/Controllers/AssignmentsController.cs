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
    public class AssignmentsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<AssignmentsController> _logger;

        public AssignmentsController(AppDbContext db, UserManager<User> userManager, ILogger<AssignmentsController> logger)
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
                if (currentUser == null) return Challenge();

                // Get student's admission to find their course
                var admission = await _db.Admissions
                    .Include(a => a.Course)
                    .ThenInclude(c => c.Subjects)
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.Id);

                if (admission == null)
                {
                    ViewBag.ErrorMessage = "No enrollment found. Please contact administrator.";
                    return View(new List<object>());
                }

                // Get assignments for all subjects in student's course
                var subjectIds = admission.Course.Subjects.Select(s => s.Id).ToList();

                var assignments = await _db.Assignments
                    .Include(a => a.Subject)
                    .ThenInclude(s => s.Course)
                    .Include(a => a.Faculty)
                    .Where(a => subjectIds.Contains(a.SubjectId))
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Course = a.Subject.Code,
                        DueDate = a.DueDate,
                        Status = a.Submissions.Any(s => s.StudentId == currentUser.Id)
                            ? (a.Submissions.First(s => s.StudentId == currentUser.Id).Status == AssignmentStatus.Graded ? "Completed" : "Submitted")
                            : (a.DueDate < DateTime.Now ? "Overdue" : "Pending"),
                        Type = a.Type.ToString(),
                        Points = a.MaxPoints
                    })
                    .OrderBy(a => a.DueDate)
                    .ToListAsync();

                ViewBag.TotalAssignments = assignments.Count();
                ViewBag.PendingAssignments = assignments.Count(a => a.Status == "Pending");
                ViewBag.OverdueAssignments = assignments.Count(a => a.Status == "Overdue");
                ViewBag.CompletedAssignments = assignments.Count(a => a.Status == "Completed" || a.Status == "Submitted");

                return View(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load assignments at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var assignment = await _db.Assignments
                    .Include(a => a.Subject)
                    .ThenInclude(s => s.Course)
                    .Include(a => a.Faculty)
                    .Include(a => a.Submissions.Where(s => s.StudentId == currentUser.Id))
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (assignment == null)
                {
                    TempData["ErrorMessage"] = "Assignment not found.";
                    return Redirect("/Student/Assignments");
                }

                // Check if student is enrolled in this course
                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.Id && a.CourseCode == assignment.Subject.Course.Code);

                if (admission == null)
                {
                    TempData["ErrorMessage"] = "You are not enrolled in this course.";
                    return Redirect("/Student/Assignments");
                }

                var submission = assignment.Submissions.FirstOrDefault();
                var assignmentDetails = new
                {
                    Id = assignment.Id,
                    Title = assignment.Title,
                    Course = assignment.Subject.Code,
                    CourseName = assignment.Subject.Course.Name,
                    Instructor = assignment.Faculty?.FullName ?? "Not Assigned",
                    DueDate = assignment.DueDate,
                    Status = submission?.Status.ToString() ?? (assignment.DueDate < DateTime.Now ? "Overdue" : "Pending"),
                    Type = assignment.Type.ToString(),
                    Points = assignment.MaxPoints,
                    Description = assignment.Description ?? "No description provided.",
                    Instructions = assignment.Instructions ?? "No specific instructions provided.",
                    SubmissionFormat = assignment.SubmissionFormat ?? "Follow general submission guidelines.",
                    IsLate = DateTime.Now > assignment.DueDate,
                    HasSubmission = submission != null,
                    SubmissionDate = submission?.SubmissionDate,
                    Grade = submission?.Grade,
                    Feedback = submission?.Feedback
                };

                ViewBag.AssignmentId = id;
                ViewBag.AssignmentTitle = assignment.Title;

                return View(assignmentDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignment details {Id}", id);
                TempData["ErrorMessage"] = "Unable to load assignment details.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Submit(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var assignment = await _db.Assignments
                    .Include(a => a.Subject)
                    .Include(a => a.Submissions.Where(s => s.StudentId == currentUser.Id))
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (assignment == null)
                {
                    TempData["ErrorMessage"] = "Assignment not found.";
                    return Redirect("/Student/Assignments");
                }

                // Check if already submitted
                var existingSubmission = assignment.Submissions.FirstOrDefault();
                if (existingSubmission != null)
                {
                    TempData["ErrorMessage"] = "Assignment already submitted.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                // Check if late submission is allowed
                var isLate = DateTime.Now > assignment.DueDate;
                if (isLate && !assignment.AllowLateSubmission)
                {
                    TempData["ErrorMessage"] = "Late submissions are not allowed for this assignment.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                var assignmentData = new
                {
                    Id = assignment.Id,
                    Title = assignment.Title,
                    Course = assignment.Subject.Code,
                    DueDate = assignment.DueDate,
                    Status = "Pending",
                    IsLate = isLate,
                    AllowLateSubmission = assignment.AllowLateSubmission,
                    MaxFileSize = assignment.MaxFileSize ?? 10
                };

                ViewBag.AssignmentId = id;
                ViewBag.AssignmentTitle = assignment.Title;
                ViewBag.MaxFileSize = assignment.MaxFileSize ?? 10;

                return View(assignmentData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignment submission page {Id}", id);
                TempData["ErrorMessage"] = "Unable to load submission page.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(Guid id, IFormFile submissionFile, string comments)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var assignment = await _db.Assignments
                    .Include(a => a.Submissions.Where(s => s.StudentId == currentUser.Id))
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (assignment == null)
                {
                    TempData["ErrorMessage"] = "Assignment not found.";
                    return Redirect("/Student/Assignments");
                }

                // Check if already submitted
                if (assignment.Submissions.Any())
                {
                    TempData["ErrorMessage"] = "Assignment already submitted.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                if (submissionFile == null || submissionFile.Length == 0)
                {
                    ModelState.AddModelError("submissionFile", "Please select a file to submit.");
                    return await Submit(id);
                }

                // Validate file size
                var maxFileSize = (assignment.MaxFileSize ?? 10) * 1024 * 1024;
                if (submissionFile.Length > maxFileSize)
                {
                    ModelState.AddModelError("submissionFile", $"File size cannot exceed {assignment.MaxFileSize ?? 10}MB.");
                    return await Submit(id);
                }

                // Create uploads directory if it doesn't exist
                var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "assignments");
                Directory.CreateDirectory(uploadsPath);

                // Generate unique filename
                var fileName = $"assignment_{id}_{currentUser.Id}_{DateTime.Now:yyyyMMddHHmmss}_{submissionFile.FileName}";
                var filePath = Path.Combine(uploadsPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await submissionFile.CopyToAsync(stream);
                }

                // Create submission record
                var submission = new AssignmentSubmission
                {
                    Id = Guid.NewGuid(),
                    AssignmentId = id,
                    StudentId = currentUser.Id,
                    SubmissionDate = DateTime.UtcNow,
                    Comments = comments ?? string.Empty,
                    FilePath = $"/uploads/assignments/{fileName}",
                    OriginalFileName = submissionFile.FileName,
                    FileSize = submissionFile.Length,
                    IsLate = DateTime.Now > assignment.DueDate,
                    Status = AssignmentStatus.Submitted,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow
                };

                _db.AssignmentSubmissions.Add(submission);
                await _db.SaveChangesAsync();

                _logger.LogInformation("User {UserId} submitted assignment {AssignmentId}: {FileName}",
                    currentUser.Id, id, fileName);

                TempData["SuccessMessage"] = "Assignment submitted successfully!";
                return Redirect($"/Student/Assignments/Details/{id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting assignment {Id} for user {UserId}", id, User.Identity?.Name);
                TempData["ErrorMessage"] = "Failed to submit assignment. Please try again.";
                return await Submit(id);
            }
        }

        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var submission = await _db.AssignmentSubmissions
                    .Include(s => s.Assignment)
                    .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == currentUser.Id);

                if (submission == null || submission.Status == AssignmentStatus.Graded)
                {
                    TempData["ErrorMessage"] = "Cannot edit this submission.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                return View(submission);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignment edit page {Id}", id);
                TempData["ErrorMessage"] = "Unable to load edit page.";
                return Redirect("/Student/Assignments");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, IFormFile newSubmissionFile, string comments)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var submission = await _db.AssignmentSubmissions
                    .Include(s => s.Assignment)
                    .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == currentUser.Id);

                if (submission == null || submission.Status == AssignmentStatus.Graded)
                {
                    TempData["ErrorMessage"] = "Cannot edit this submission.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                if (newSubmissionFile != null && newSubmissionFile.Length > 0)
                {
                    // Validate file size
                    var maxFileSize = (submission.Assignment.MaxFileSize ?? 10) * 1024 * 1024;
                    if (newSubmissionFile.Length > maxFileSize)
                    {
                        ModelState.AddModelError("newSubmissionFile", $"File size cannot exceed {submission.Assignment.MaxFileSize ?? 10}MB.");
                        return View(submission);
                    }

                    // Delete old file
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", submission.FilePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }

                    // Save new file
                    var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "assignments");
                    var fileName = $"assignment_{id}_{currentUser.Id}_{DateTime.Now:yyyyMMddHHmmss}_{newSubmissionFile.FileName}";
                    var filePath = Path.Combine(uploadsPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await newSubmissionFile.CopyToAsync(stream);
                    }

                    // Update submission
                    submission.FilePath = $"/uploads/assignments/{fileName}";
                    submission.OriginalFileName = newSubmissionFile.FileName;
                    submission.FileSize = newSubmissionFile.Length;
                }

                if (!string.IsNullOrEmpty(comments))
                {
                    submission.Comments = comments;
                }

                submission.SubmissionDate = DateTime.UtcNow;
                submission.UpdatedAtUtc = DateTime.UtcNow;
                submission.IsLate = DateTime.Now > submission.Assignment.DueDate;

                await _db.SaveChangesAsync();

                TempData["SuccessMessage"] = "Submission updated successfully!";
                return Redirect($"/Student/Assignments/Details/{id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating assignment submission {Id}", id);
                TempData["ErrorMessage"] = "Failed to update submission.";
                return Redirect($"/Student/Assignments/Details/{id}");
            }
        }

        public async Task<IActionResult> DownloadInstructions(Guid id)
        {
            try
            {
                var assignment = await _db.Assignments
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (assignment == null || string.IsNullOrEmpty(assignment.AttachmentPath))
                {
                    TempData["ErrorMessage"] = "Instructions file not found.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", assignment.AttachmentPath.TrimStart('/'));
                if (!System.IO.File.Exists(filePath))
                {
                    TempData["ErrorMessage"] = "Instructions file not found.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var fileName = Path.GetFileName(filePath);
                var contentType = "application/octet-stream";

                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading instructions for assignment {Id}", id);
                TempData["ErrorMessage"] = "Error downloading instructions.";
                return Redirect($"/Student/Assignments/Details/{id}");
            }
        }

        public async Task<IActionResult> DownloadSubmission(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var submission = await _db.AssignmentSubmissions
                    .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == currentUser.Id);

                if (submission == null)
                {
                    TempData["ErrorMessage"] = "Submission not found.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", submission.FilePath.TrimStart('/'));
                if (!System.IO.File.Exists(filePath))
                {
                    TempData["ErrorMessage"] = "Submission file not found.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var contentType = "application/octet-stream";

                return File(fileBytes, contentType, submission.OriginalFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading submission for assignment {Id}", id);
                TempData["ErrorMessage"] = "Error downloading submission.";
                return Redirect($"/Student/Assignments/Details/{id}");
            }
        }

        public async Task<IActionResult> ViewFeedback(Guid id)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var submission = await _db.AssignmentSubmissions
                    .Include(s => s.Assignment)
                    .Include(s => s.GradedByFaculty)
                    .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == currentUser.Id);

                if (submission == null || submission.Status != AssignmentStatus.Graded)
                {
                    TempData["ErrorMessage"] = "Feedback not available.";
                    return Redirect($"/Student/Assignments/Details/{id}");
                }

                return View(submission);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading feedback for assignment {Id}", id);
                TempData["ErrorMessage"] = "Unable to load feedback.";
                return Redirect("/Student/Assignments");
            }
        }

        public async Task<IActionResult> Calendar()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var admission = await _db.Admissions
                    .Include(a => a.Course)
                    .ThenInclude(c => c.Subjects)
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.Id);

                if (admission == null)
                {
                    ViewBag.ErrorMessage = "No enrollment found.";
                    return View(new List<object>());
                }

                var subjectIds = admission.Course.Subjects.Select(s => s.Id).ToList();
                var assignments = await _db.Assignments
                    .Include(a => a.Subject)
                    .Where(a => subjectIds.Contains(a.SubjectId))
                    .OrderBy(a => a.DueDate)
                    .ToListAsync();

                return View(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments calendar");
                ViewBag.ErrorMessage = "Unable to load calendar.";
                return View(new List<Assignment>());
            }
        }

        public async Task<IActionResult> Pending()
        {
            return await GetAssignmentsByStatus("Pending");
        }

        public async Task<IActionResult> Completed()
        {
            return await GetAssignmentsByStatus("Completed");
        }

        public async Task<IActionResult> Overdue()
        {
            return await GetAssignmentsByStatus("Overdue");
        }

        private async Task<IActionResult> GetAssignmentsByStatus(string status)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var admission = await _db.Admissions
                    .Include(a => a.Course)
                    .ThenInclude(c => c.Subjects)
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.Id);

                if (admission == null)
                {
                    ViewBag.ErrorMessage = "No enrollment found.";
                    return View(status, new List<object>());
                }

                var subjectIds = admission.Course.Subjects.Select(s => s.Id).ToList();
                var query = _db.Assignments
                    .Include(a => a.Subject)
                    .Include(a => a.Submissions.Where(s => s.StudentId == currentUser.Id))
                    .Where(a => subjectIds.Contains(a.SubjectId));

                switch (status)
                {
                    case "Pending":
                        query = query.Where(a => !a.Submissions.Any() && a.DueDate >= DateTime.Now);
                        break;
                    case "Completed":
                        query = query.Where(a => a.Submissions.Any(s => s.Status == AssignmentStatus.Graded || s.Status == AssignmentStatus.Submitted));
                        break;
                    case "Overdue":
                        query = query.Where(a => !a.Submissions.Any() && a.DueDate < DateTime.Now);
                        break;
                }

                var assignments = await query.OrderBy(a => a.DueDate).ToListAsync();
                ViewBag.Status = status;
                return View(status, assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading {Status} assignments", status);
                ViewBag.ErrorMessage = $"Unable to load {status.ToLower()} assignments.";
                return View(status, new List<Assignment>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestExtension(Guid assignmentId, string reason)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var assignment = await _db.Assignments
                    .Include(a => a.Faculty)
                    .FirstOrDefaultAsync(a => a.Id == assignmentId);

                if (assignment == null)
                {
                    TempData["ErrorMessage"] = "Assignment not found.";
                    return Redirect("/Student/Assignments");
                }

                // Check if already submitted
                var existingSubmission = await _db.AssignmentSubmissions
                    .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == currentUser.Id);

                if (existingSubmission != null)
                {
                    TempData["ErrorMessage"] = "Cannot request extension for submitted assignment.";
                    return Redirect($"/Student/Assignments/Details/{assignmentId}");
                }

                // Here you would typically create an extension request record
                // For now, we'll just log it and show a success message
                _logger.LogInformation("Extension request from {UserId} for assignment {AssignmentId}: {Reason}",
                    currentUser.Id, assignmentId, reason);

                TempData["SuccessMessage"] = "Extension request submitted. You will be notified of the decision.";
                return Redirect($"/Student/Assignments/Details/{assignmentId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error requesting extension for assignment {AssignmentId}", assignmentId);
                TempData["ErrorMessage"] = "Failed to submit extension request.";
                return Redirect($"/Student/Assignments/Details/{assignmentId}");
            }
        }
    }
}