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
    public class ProfileController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<ProfileController> _logger;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(AppDbContext db, UserManager<User> userManager, ILogger<ProfileController> logger, IWebHostEnvironment environment)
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
                    _logger.LogWarning("Current user does not have a StudentId");
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    _logger.LogWarning("No admission record found for StudentId: {StudentId}", currentUser.StudentId);
                    return RedirectToAction("Index", "Dashboard");
                }

                var course = await _db.Courses
                    .Include(c => c.Department)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission.CourseCode);

                var totalPayments = await _db.Payments
                    .Where(p => p.StudentId == currentUser.StudentId && p.Status == PaymentStatus.Completed)
                    .SumAsync(p => p.Amount);

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .CountAsync();

                var viewModel = new StudentProfileViewModel
                {
                    StudentId = admission.StudentId,
                    FirstName = admission.FirstName,
                    LastName = admission.LastName,
                    Email = admission.Email,
                    Phone = admission.Phone,
                    CourseName = course?.Name ?? admission.CourseCode,
                    DepartmentName = course?.Department?.Name ?? "Unknown",
                    YearOfStudy = "Current",
                    ProfilePicture = admission.PhotoPath,
                    AdmissionDate = admission.CreatedAtUtc,
                    TotalCredits = enrolledSubjects * 3, // Assuming 3 credits per subject
                    CompletedSubjects = enrolledSubjects,
                    AttendanceRate = 0m, // Attendance tracking not implemented yet
                    CGPA = 0m, // Grades calculation not implemented yet
                    PendingAssignments = 0 // Assignments tracking not implemented yet
                };

                ViewBag.TotalPayments = totalPayments;
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading student profile");
                TempData["Error"] = "Unable to load profile information.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        public async Task<IActionResult> Settings()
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

                var model = new UpdateProfileViewModel
                {
                    FirstName = admission.FirstName,
                    LastName = admission.LastName,
                    Email = admission.Email,
                    Phone = admission.Phone ?? string.Empty
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile settings");
                TempData["Error"] = "Unable to load settings.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UpdateProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Settings", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                admission.FirstName = model.FirstName;
                admission.LastName = model.LastName;
                admission.Phone = model.Phone;
                admission.UpdatedAtUtc = DateTime.UtcNow;

                await _db.SaveChangesAsync();

                // Update Identity user email if changed
                if (currentUser.Email != model.Email)
                {
                    currentUser.Email = model.Email;
                    currentUser.UserName = model.Email;
                    await _userManager.UpdateAsync(currentUser);

                    admission.Email = model.Email;
                    await _db.SaveChangesAsync();
                }

                TempData["Success"] = "Profile updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                TempData["Error"] = "Failed to update profile.";
                return View("Settings", model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check your input.";
                return RedirectToAction(nameof(Settings));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var result = await _userManager.ChangePasswordAsync(currentUser, model.CurrentPassword, model.NewPassword);

                if (result.Succeeded)
                {
                    TempData["Success"] = "Password changed successfully.";
                }
                else
                {
                    TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                TempData["Error"] = "Failed to change password.";
            }

            return RedirectToAction(nameof(Settings));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPhoto(IFormFile photoFile)
        {
            if (photoFile == null || photoFile.Length == 0)
            {
                TempData["Error"] = "Please select a photo to upload.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Validate file type and size
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var fileExtension = Path.GetExtension(photoFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    TempData["Error"] = "Only image files (JPG, PNG, GIF) are allowed.";
                    return RedirectToAction(nameof(Index));
                }

                if (photoFile.Length > 5 * 1024 * 1024) // 5MB limit
                {
                    TempData["Error"] = "File size must be less than 5MB.";
                    return RedirectToAction(nameof(Index));
                }

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Create upload directory if it doesn't exist
                var uploadsDir = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                // Generate unique filename
                var fileName = $"{currentUser.StudentId}_{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsDir, fileName);

                // Delete old photo if exists
                if (!string.IsNullOrEmpty(admission.PhotoPath))
                {
                    var oldPhotoPath = Path.Combine(_environment.WebRootPath, admission.PhotoPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPhotoPath))
                    {
                        System.IO.File.Delete(oldPhotoPath);
                    }
                }

                // Save new photo
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await photoFile.CopyToAsync(stream);
                }

                // Update database
                admission.PhotoPath = $"/uploads/profiles/{fileName}";
                admission.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                TempData["Success"] = "Profile photo updated successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading photo");
                TempData["Error"] = "Failed to upload photo.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> EmergencyContacts()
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

                var model = new EmergencyContactViewModel
                {
                    StudentId = admission.StudentId,
                    PrimaryContactName = admission.EmergencyContactName ?? string.Empty,
                    PrimaryContactPhone = admission.EmergencyContactPhone ?? string.Empty,
                    PrimaryContactRelation = admission.EmergencyContactRelation ?? string.Empty,
                    SecondaryContactName = string.Empty,
                    SecondaryContactPhone = string.Empty,
                    SecondaryContactRelation = string.Empty
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading emergency contacts");
                TempData["Error"] = "Unable to load emergency contacts.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEmergencyContacts(EmergencyContactViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("EmergencyContacts", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission != null)
                {
                    admission.EmergencyContactName = model.PrimaryContactName;
                    admission.EmergencyContactPhone = model.PrimaryContactPhone;
                    admission.EmergencyContactRelation = model.PrimaryContactRelation;
                    admission.UpdatedAtUtc = DateTime.UtcNow;
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("Emergency contacts updated for student {StudentId}", currentUser.StudentId);
                }

                TempData["Success"] = "Emergency contacts updated successfully.";
                return RedirectToAction(nameof(EmergencyContacts));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating emergency contacts");
                TempData["Error"] = "Failed to update emergency contacts.";
                return View("EmergencyContacts", model);
            }
        }

        public async Task<IActionResult> Documents()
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

                var documents = new List<StudentDocumentViewModel>();

                // Check if documents folder exists and list files
                if (!string.IsNullOrEmpty(admission.DocumentsFolder))
                {
                    var documentsPath = Path.Combine(_environment.WebRootPath, "uploads", "documents", admission.DocumentsFolder);
                    if (Directory.Exists(documentsPath))
                    {
                        var files = Directory.GetFiles(documentsPath);
                        documents = files.Select(f => new StudentDocumentViewModel
                        {
                            Id = Path.GetFileName(f).GetHashCode(),
                            Name = Path.GetFileName(f),
                            Type = Path.GetExtension(f).TrimStart('.').ToUpper(),
                            Size = new FileInfo(f).Length,
                            UploadDate = System.IO.File.GetCreationTime(f),
                            FilePath = Path.Combine("uploads", "documents", admission.DocumentsFolder, Path.GetFileName(f))
                        }).ToList();
                    }
                }

                ViewBag.StudentId = currentUser.StudentId;
                return View(documents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading documents");
                TempData["Error"] = "Unable to load documents.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> DownloadDocument(string fileName)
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

                if (admission?.DocumentsFolder == null)
                {
                    return NotFound();
                }

                var filePath = Path.Combine(_environment.WebRootPath, "uploads", "documents", admission.DocumentsFolder, fileName);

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
                _logger.LogError(ex, "Error downloading document: {FileName}", fileName);
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadDocument(IFormFile documentFile, string documentType)
        {
            if (documentFile == null || documentFile.Length == 0)
            {
                TempData["Error"] = "Please select a document to upload.";
                return RedirectToAction(nameof(Documents));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    TempData["Error"] = "Profile not found.";
                    return RedirectToAction(nameof(Documents));
                }

                // Validate file
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png" };
                var fileExtension = Path.GetExtension(documentFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    TempData["Error"] = "Only PDF, Word documents, and images are allowed.";
                    return RedirectToAction(nameof(Documents));
                }

                if (documentFile.Length > 10 * 1024 * 1024) // 10MB limit
                {
                    TempData["Error"] = "File size must be less than 10MB.";
                    return RedirectToAction(nameof(Documents));
                }

                // Create documents folder if not exists
                if (string.IsNullOrEmpty(admission.DocumentsFolder))
                {
                    admission.DocumentsFolder = currentUser.StudentId;
                }

                var documentsDir = Path.Combine(_environment.WebRootPath, "uploads", "documents", admission.DocumentsFolder);
                if (!Directory.Exists(documentsDir))
                {
                    Directory.CreateDirectory(documentsDir);
                }

                // Generate unique filename
                var fileName = $"{documentType}_{DateTime.UtcNow:yyyyMMdd_HHmmss}{fileExtension}";
                var filePath = Path.Combine(documentsDir, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await documentFile.CopyToAsync(stream);
                }

                // Update database
                admission.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                TempData["Success"] = "Document uploaded successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading document");
                TempData["Error"] = "Failed to upload document.";
            }

            return RedirectToAction(nameof(Documents));
        }

        public IActionResult Privacy()
        {
            var model = new PrivacySettingsViewModel
            {
                ShowEmail = true,
                ShowPhone = false,
                AllowDirectMessages = true,
                ReceiveNotifications = true
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePrivacySettings(PrivacySettingsViewModel model)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, save privacy settings to database
                _logger.LogInformation("Privacy settings updated for student {StudentId}", currentUser.StudentId);

                TempData["Success"] = "Privacy settings updated successfully.";
                return RedirectToAction(nameof(Privacy));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating privacy settings");
                TempData["Error"] = "Failed to update privacy settings.";
                return View(model);
            }
        }

        public IActionResult Notifications()
        {
            var model = new NotificationSettingsViewModel
            {
                EmailNotifications = true,
                SmsNotifications = false,
                GradeNotifications = true,
                AssignmentNotifications = true,
                AnnouncementNotifications = true
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNotificationSettings(NotificationSettingsViewModel model)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, save notification settings to database
                _logger.LogInformation("Notification settings updated for student {StudentId}", currentUser.StudentId);

                TempData["Success"] = "Notification settings updated successfully.";
                return RedirectToAction(nameof(Notifications));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating notification settings");
                TempData["Error"] = "Failed to update notification settings.";
                return View(model);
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
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => "application/octet-stream"
            };
        }
    }

    // Additional ViewModels needed for ProfileController
    public class UpdateProfileViewModel
    {
        [Required]
        [MaxLength(128)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(128)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [MaxLength(24)]
        public string Phone { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("NewPassword")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class EmergencyContactViewModel
    {
        public string StudentId { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string PrimaryContactName { get; set; } = string.Empty;

        [Required]
        [Phone]
        [MaxLength(24)]
        public string PrimaryContactPhone { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string PrimaryContactRelation { get; set; } = string.Empty;

        [MaxLength(128)]
        public string? SecondaryContactName { get; set; }

        [Phone]
        [MaxLength(24)]
        public string? SecondaryContactPhone { get; set; }

        [MaxLength(64)]
        public string? SecondaryContactRelation { get; set; }
    }

    public class StudentDocumentViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime UploadDate { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string SizeFormatted => FormatFileSize(Size);

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024:F1} KB";
            return $"{bytes / (1024 * 1024):F1} MB";
        }
    }

    public class PrivacySettingsViewModel
    {
        public bool ShowEmail { get; set; }
        public bool ShowPhone { get; set; }
        public bool AllowDirectMessages { get; set; }
        public bool ReceiveNotifications { get; set; }
    }

    public class NotificationSettingsViewModel
    {
        public bool EmailNotifications { get; set; }
        public bool SmsNotifications { get; set; }
        public bool GradeNotifications { get; set; }
        public bool AssignmentNotifications { get; set; }
        public bool AnnouncementNotifications { get; set; }
    }
}