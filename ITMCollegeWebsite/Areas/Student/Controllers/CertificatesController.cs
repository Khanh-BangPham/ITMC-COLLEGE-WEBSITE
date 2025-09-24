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
    public class CertificatesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<CertificatesController> _logger;

        public CertificatesController(AppDbContext db, UserManager<User> userManager, ILogger<CertificatesController> logger)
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

                var earnedCertificates = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.StudentId && sc.Status == CertificateStatus.Awarded)
                    .CountAsync();

                var inProgressCertificates = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.StudentId &&
                               (sc.Status == CertificateStatus.InProgress || sc.Status == CertificateStatus.Applied))
                    .CountAsync();

                var availableCertificates = await _db.Certificates
                    .Where(c => c.IsActive && (c.ExpiryDate == null || c.ExpiryDate > DateTime.UtcNow))
                    .Where(c => !_db.StudentCertificates.Any(sc => sc.CertificateId == c.Id && sc.StudentId == currentUser.StudentId))
                    .CountAsync();

                var recentActivity = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.StudentId)
                    .Include(sc => sc.Certificate)
                    .OrderByDescending(sc => sc.UpdatedAtUtc)
                    .Take(5)
                    .Select(sc => new {
                        Type = sc.Status == CertificateStatus.Awarded ? "Earned" :
                               sc.Status == CertificateStatus.Applied ? "Applied" : "In Progress",
                        Title = sc.Certificate != null ? sc.Certificate.Title : "Unknown",
                        Date = sc.UpdatedAtUtc,
                        Status = sc.Status.ToString()
                    })
                    .ToListAsync();

                var categories = await _db.Certificates
                    .Where(c => c.IsActive)
                    .GroupBy(c => c.Category)
                    .Select(g => new {
                        Name = g.Key.ToString(),
                        Count = g.Count(),
                        Icon = GetCategoryIcon(g.Key)
                    })
                    .ToListAsync();

                var certificatesData = new
                {
                    Summary = new
                    {
                        EarnedCertificates = earnedCertificates,
                        InProgressCertificates = inProgressCertificates,
                        AvailableCertificates = availableCertificates,
                        DigitalBadges = earnedCertificates
                    },
                    RecentActivity = recentActivity,
                    Categories = categories
                };

                ViewBag.CertificatesData = certificatesData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificates overview for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load certificates at this time.";
                ViewBag.CertificatesData = new { Summary = new { EarnedCertificates = 0, InProgressCertificates = 0, AvailableCertificates = 0, DigitalBadges = 0 }, RecentActivity = new List<object>(), Categories = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> Available()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var availableCertificates = await _db.Certificates
                    .Where(c => c.IsActive && (c.ExpiryDate == null || c.ExpiryDate > DateTime.UtcNow))
                    .Where(c => !_db.StudentCertificates.Any(sc => sc.CertificateId == c.Id && sc.StudentId == currentUser.StudentId))
                    .Select(c => new {
                        Id = c.Id,
                        Title = c.Title,
                        Category = c.Category.ToString(),
                        Duration = $"{c.DurationWeeks} weeks",
                        Difficulty = c.Difficulty.ToString(),
                        Prerequisites = c.Prerequisites,
                        Description = c.Description,
                        IsEligible = true
                    })
                    .ToListAsync();

                ViewBag.AvailableCertificates = availableCertificates;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading available certificates for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load available certificates at this time.";
                ViewBag.AvailableCertificates = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Earned()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var earnedCertificates = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.StudentId && sc.Status == CertificateStatus.Awarded)
                    .Include(sc => sc.Certificate)
                    .OrderByDescending(sc => sc.AwardedAt)
                    .Select(sc => new {
                        Id = sc.Id,
                        Title = sc.Certificate != null ? sc.Certificate.Title : "Unknown",
                        Category = sc.Certificate != null ? sc.Certificate.Category.ToString() : "Unknown",
                        IssueDate = sc.AwardedAt ?? sc.UpdatedAtUtc,
                        ExpiryDate = (DateTime?)null,
                        Grade = sc.Score.HasValue ? GetGrade(sc.Score.Value) : "Pass",
                        CredentialId = sc.CertificateCode,
                        IsExpired = false,
                        CanDownload = !string.IsNullOrEmpty(sc.CertificateFilePath)
                    })
                    .ToListAsync();

                ViewBag.EarnedCertificates = earnedCertificates;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading earned certificates for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load earned certificates at this time.";
                ViewBag.EarnedCertificates = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> InProgress()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var inProgressCertificates = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.StudentId &&
                               (sc.Status == CertificateStatus.InProgress || sc.Status == CertificateStatus.Applied))
                    .Include(sc => sc.Certificate)
                    .OrderByDescending(sc => sc.UpdatedAtUtc)
                    .Select(sc => new {
                        Id = sc.Id,
                        Title = sc.Certificate != null ? sc.Certificate.Title : "Unknown",
                        Category = sc.Certificate != null ? sc.Certificate.Category.ToString() : "Unknown",
                        Status = sc.Status.ToString(),
                        StartedDate = sc.StartedAt ?? sc.CreatedAtUtc,
                        Progress = GetProgress(sc.Status),
                        EstimatedCompletion = sc.StartedAt.HasValue ? sc.StartedAt.Value.AddDays((sc.Certificate != null ? sc.Certificate.DurationWeeks : 1) * 7) : (DateTime?)null
                    })
                    .ToListAsync();

                ViewBag.InProgressCertificates = inProgressCertificates;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading in-progress certificates for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load in-progress certificates at this time.";
                ViewBag.InProgressCertificates = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Details(Guid certificateId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var certificate = await _db.Certificates
                    .FirstOrDefaultAsync(c => c.Id == certificateId && c.IsActive);

                if (certificate == null)
                {
                    ViewBag.ErrorMessage = "Certificate not found.";
                    return View();
                }

                var studentCertificate = await _db.StudentCertificates
                    .FirstOrDefaultAsync(sc => sc.CertificateId == certificateId && sc.StudentId == currentUser.StudentId);

                var certificateDetails = new
                {
                    Id = certificate.Id,
                    Title = certificate.Title,
                    Description = certificate.Description,
                    Category = certificate.Category.ToString(),
                    Difficulty = certificate.Difficulty.ToString(),
                    Duration = $"{certificate.DurationWeeks} weeks",
                    Prerequisites = certificate.Prerequisites.Split(',').Where(p => !string.IsNullOrWhiteSpace(p)).ToArray(),
                    IsEnrolled = studentCertificate != null,
                    Status = studentCertificate?.Status.ToString() ?? "Available",
                    ImagePath = certificate.ImagePath
                };

                ViewBag.CertificateDetails = certificateDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificate details for certificate {CertificateId}", certificateId);
                ViewBag.ErrorMessage = "Unable to load certificate details at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Apply(Guid certificateId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Json(new { success = false, message = "User not authenticated" });

                var certificate = await _db.Certificates
                    .FirstOrDefaultAsync(c => c.Id == certificateId && c.IsActive);

                if (certificate == null)
                    return Json(new { success = false, message = "Certificate not found" });

                var existingApplication = await _db.StudentCertificates
                    .FirstOrDefaultAsync(sc => sc.CertificateId == certificateId && sc.StudentId == currentUser.StudentId);

                if (existingApplication != null)
                    return Json(new { success = false, message = "Already applied for this certificate" });

                var studentCertificate = new StudentCertificate
                {
                    CertificateId = certificateId,
                    StudentId = currentUser.StudentId,
                    Status = CertificateStatus.Applied,
                    StartedAt = DateTime.UtcNow
                };

                _db.StudentCertificates.Add(studentCertificate);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Student {StudentId} applied for certificate {CertificateId}", currentUser.StudentId, certificateId);

                return Json(new { success = true, message = "Successfully applied for certificate" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying for certificate {CertificateId}", certificateId);
                return Json(new { success = false, message = "Failed to apply for certificate" });
            }
        }

        public async Task<IActionResult> Download(Guid studentCertificateId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return NotFound();

                var studentCertificate = await _db.StudentCertificates
                    .Include(sc => sc.Certificate)
                    .FirstOrDefaultAsync(sc => sc.Id == studentCertificateId &&
                                             sc.StudentId == currentUser.StudentId &&
                                             sc.Status == CertificateStatus.Awarded);

                if (studentCertificate?.Certificate == null)
                    return NotFound();

                // Generate a simple certificate content
                var certificateContent = $"Certificate of Achievement\n\n" +
                                       $"This certifies that {currentUser.FirstName} {currentUser.LastName}\n" +
                                       $"has successfully completed the course:\n\n" +
                                       $"{studentCertificate.Certificate.Title}\n\n" +
                                       $"Awarded on: {studentCertificate.AwardedAt:MMMM dd, yyyy}\n" +
                                       $"Certificate ID: {studentCertificate.CertificateCode}";

                var bytes = System.Text.Encoding.UTF8.GetBytes(certificateContent);
                return File(bytes, "application/pdf", $"certificate_{studentCertificate.CertificateCode}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading certificate {StudentCertificateId}", studentCertificateId);
                return NotFound();
            }
        }

        public IActionResult Verify(string certificateCode)
        {
            var verificationResult = !string.IsNullOrEmpty(certificateCode) ? new
            {
                IsValid = true,
                CertificateCode = certificateCode,
                StudentName = "Student Name",
                CertificateTitle = "Certificate Title",
                IssueDate = DateTime.Now.AddDays(-30),
                Status = "Valid"
            } : null;

            ViewBag.VerificationResult = verificationResult;
            return View();
        }

        private string GetCategoryIcon(CertificateCategory category)
        {
            return category switch
            {
                CertificateCategory.Programming => "fas fa-code",
                CertificateCategory.Database => "fas fa-database",
                CertificateCategory.WebDevelopment => "fas fa-globe",
                CertificateCategory.ProjectManagement => "fas fa-tasks",
                CertificateCategory.CloudComputing => "fas fa-cloud",
                CertificateCategory.DataScience => "fas fa-chart-bar",
                CertificateCategory.CyberSecurity => "fas fa-shield-alt",
                CertificateCategory.MobileApps => "fas fa-mobile-alt",
                _ => "fas fa-certificate"
            };
        }

        private string GetGrade(decimal score)
        {
            return score switch
            {
                >= 90 => "A",
                >= 80 => "B",
                >= 70 => "C",
                >= 60 => "D",
                _ => "F"
            };
        }

        private int GetProgress(CertificateStatus status)
        {
            return status switch
            {
                CertificateStatus.Applied => 25,
                CertificateStatus.InProgress => 50,
                CertificateStatus.Completed => 75,
                CertificateStatus.Awarded => 100,
                _ => 0
            };
        }
    }
}