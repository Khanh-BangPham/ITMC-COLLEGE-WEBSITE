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
    public class DownloadsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<DownloadsController> _logger;

        public DownloadsController(AppDbContext db, UserManager<User> userManager, ILogger<DownloadsController> logger)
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

                // Get real downloads overview from database
                var totalDownloads = await _db.DownloadFiles.CountAsync();
                var newFiles = await _db.DownloadFiles
                    .Where(f => f.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .CountAsync();

                var categories = await _db.DownloadFiles
                    .GroupBy(f => f.Category)
                    .Select(g => new {
                        Name = g.Key.ToString(),
                        Count = g.Count(),
                        Icon = GetCategoryIcon(g.Key)
                    })
                    .ToListAsync();

                var recentFiles = await _db.DownloadFiles
                    .Where(f => f.IsActive)
                    .OrderByDescending(f => f.CreatedAtUtc)
                    .Take(10)
                    .Select(f => new {
                        Id = f.Id,
                        Name = f.Title,
                        Category = f.Category.ToString(),
                        Size = FormatFileSize(f.FileSize),
                        UploadedDate = f.CreatedAtUtc,
                        Downloads = f.DownloadCount,
                        IsNew = f.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7)
                    })
                    .ToListAsync();

                var downloadsOverview = new
                {
                    TotalDownloads = totalDownloads,
                    NewFiles = newFiles,
                    Categories = categories,
                    RecentFiles = recentFiles
                };

                ViewBag.DownloadsOverview = downloadsOverview;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading downloads overview for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load downloads at this time.";
                return View();
            }
        }

        private static string GetCategoryIcon(DownloadCategory category)
        {
            return category switch
            {
                DownloadCategory.AcademicForms => "fas fa-file-alt",
                DownloadCategory.Templates => "fas fa-file-contract",
                DownloadCategory.Software => "fas fa-download",
                DownloadCategory.Certificates => "fas fa-certificate",
                DownloadCategory.Documents => "fas fa-file-pdf",
                _ => "fas fa-file"
            };
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024:F1} KB";
            return $"{bytes / (1024 * 1024):F1} MB";
        }

        public async Task<IActionResult> Forms()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real academic forms from database
                var forms = await _db.DownloadFiles
                    .Where(f => f.IsActive && f.Category == DownloadCategory.AcademicForms)
                    .OrderByDescending(f => f.CreatedAtUtc)
                    .Select(f => new {
                        Id = f.Id,
                        Title = f.Title,
                        Description = f.Description,
                        Category = f.Category.ToString(),
                        Size = FormatFileSize(f.FileSize),
                        Version = f.Version,
                        LastUpdated = f.UpdatedAtUtc ?? f.CreatedAtUtc,
                        Downloads = f.DownloadCount,
                        IsRequired = f.IsRequired
                    })
                    .ToListAsync();

                ViewBag.Forms = forms;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading forms for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load forms at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Templates()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real templates from database
                var templates = await _db.DownloadFiles
                    .Where(f => f.IsActive && f.Category == DownloadCategory.Templates)
                    .OrderByDescending(f => f.DownloadCount)
                    .Select(f => new {
                        Id = f.Id,
                        Title = f.Title,
                        Description = f.Description,
                        Type = f.FileFormat,
                        Size = FormatFileSize(f.FileSize),
                        Subject = f.Tags, // Using tags as subject for now
                        Downloads = f.DownloadCount,
                        Rating = 4.5 // This would come from a rating system
                    })
                    .ToListAsync();

                ViewBag.Templates = templates;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading templates for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load templates at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Software()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real software downloads from database
                var software = await _db.SoftwareDownloads
                    .Where(s => s.IsActive)
                    .OrderByDescending(s => s.DownloadCount)
                    .Select(s => new {
                        Id = s.Id,
                        Title = s.Title,
                        Description = s.Description,
                        Category = s.Category,
                        Version = s.Version,
                        Size = s.Size,
                        Platform = s.Platform,
                        License = s.License,
                        Downloads = s.DownloadCount,
                        IsRecommended = s.IsRecommended
                    })
                    .ToListAsync();

                ViewBag.Software = software;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading software for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load software at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Certificates()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real certificates from database
                var certificates = await _db.StudentCertificates
                    .Where(sc => sc.StudentId == currentUser.Id)
                    .Include(sc => sc.Certificate)
                    .OrderByDescending(sc => sc.CreatedAtUtc)
                    .Select(sc => new {
                        Id = sc.Id,
                        Title = sc.Certificate!.Title,
                        Description = sc.Certificate.Description,
                        Course = sc.Certificate.Title, // Using certificate title as course
                        IssueDate = sc.AwardedAt ?? sc.CompletedAt ?? sc.StartedAt,
                        Status = sc.Status.ToString(),
                        Type = sc.Certificate.Category.ToString()
                    })
                    .ToListAsync();

                ViewBag.Certificates = certificates;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificates for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load certificates at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Download(Guid fileId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get file from database
                var file = await _db.DownloadFiles
                    .FirstOrDefaultAsync(f => f.Id == fileId && f.IsActive);

                if (file == null)
                {
                    TempData["ErrorMessage"] = "File not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Record download history
                var downloadHistory = new DownloadHistory
                {
                    DownloadFileId = fileId,
                    UserId = currentUser.Id,
                    DownloadedAt = DateTime.UtcNow,
                    UserAgent = Request.Headers["User-Agent"].ToString(),
                    IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                };

                _db.DownloadHistories.Add(downloadHistory);

                // Update download count
                file.DownloadCount++;
                file.UpdatedAtUtc = DateTime.UtcNow;

                await _db.SaveChangesAsync();

                _logger.LogInformation("File {FileId} downloaded by user {UserId}", fileId, currentUser.Id);

                // Return actual file
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", file.FilePath);
                if (!System.IO.File.Exists(filePath))
                {
                    TempData["ErrorMessage"] = "File not found on server.";
                    return RedirectToAction(nameof(Index));
                }

                return PhysicalFile(filePath, GetContentType(file.FileFormat), file.OriginalFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file {FileId}", fileId);
                TempData["ErrorMessage"] = "Unable to download file at this time.";
                return RedirectToAction(nameof(Index));
            }
        }

        private static string GetContentType(string fileFormat)
        {
            return fileFormat.ToLower() switch
            {
                "pdf" => "application/pdf",
                "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                "zip" => "application/zip",
                "exe" => "application/octet-stream",
                "jpg" or "jpeg" => "image/jpeg",
                "png" => "image/png",
                _ => "application/octet-stream"
            };
        }

        public async Task<IActionResult> DownloadForm(string formType)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock form download logic
                _logger.LogInformation("Form {FormType} downloaded by user {UserId}", formType, currentUser.Id);

                var fileName = $"{formType}-form.pdf";
                var content = System.Text.Encoding.UTF8.GetBytes($"Mock form content for {formType}");

                return File(content, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading form {FormType}", formType);
                TempData["ErrorMessage"] = "Unable to download form at this time.";
                return RedirectToAction(nameof(Forms));
            }
        }

        public async Task<IActionResult> DownloadSoftware(int softwareId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock software download logic
                _logger.LogInformation("Software {SoftwareId} downloaded by user {UserId}", softwareId, currentUser.Id);

                var fileName = $"software-package-{softwareId}.zip";
                var content = System.Text.Encoding.UTF8.GetBytes($"Mock software package for software {softwareId}");

                return File(content, "application/zip", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading software {SoftwareId}", softwareId);
                TempData["ErrorMessage"] = "Unable to download software at this time.";
                return RedirectToAction(nameof(Software));
            }
        }

        public async Task<IActionResult> MyDownloads()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real user's download history from database
                var downloadHistory = await _db.DownloadHistories
                    .Where(dh => dh.UserId == currentUser.Id)
                    .Include(dh => dh.DownloadFile)
                    .OrderByDescending(dh => dh.DownloadedAt)
                    .Select(dh => new {
                        Id = dh.Id,
                        FileName = dh.DownloadFile!.OriginalFileName,
                        Category = dh.DownloadFile.Category.ToString(),
                        DownloadDate = dh.DownloadedAt,
                        Size = FormatFileSize(dh.DownloadFile.FileSize),
                        Status = "Completed"
                    })
                    .ToListAsync();

                var totalDownloads = downloadHistory.Count;
                var totalSize = await _db.DownloadHistories
                    .Where(dh => dh.UserId == currentUser.Id)
                    .Include(dh => dh.DownloadFile)
                    .SumAsync(dh => dh.DownloadFile!.FileSize);

                ViewBag.DownloadHistory = downloadHistory;
                ViewBag.TotalDownloads = totalDownloads;
                ViewBag.TotalSize = FormatFileSize(totalSize);

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading download history for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load download history at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Popular()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real popular downloads from database
                var popularDownloads = await _db.DownloadFiles
                    .Where(f => f.IsActive)
                    .OrderByDescending(f => f.DownloadCount)
                    .Take(10)
                    .Select(f => new {
                        Id = f.Id,
                        Title = f.Title,
                        Category = f.Category.ToString(),
                        Downloads = f.DownloadCount,
                        Rating = 4.5, // This would come from a rating system
                        Size = FormatFileSize(f.FileSize)
                    })
                    .ToListAsync();

                ViewBag.PopularDownloads = popularDownloads;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading popular downloads for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load popular downloads at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Recent()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real recent downloads from database
                var recentDownloads = await _db.DownloadFiles
                    .Where(f => f.IsActive)
                    .OrderByDescending(f => f.CreatedAtUtc)
                    .Take(10)
                    .Select(f => new {
                        Id = f.Id,
                        Title = f.Title,
                        Category = f.Category.ToString(),
                        UploadedDate = f.CreatedAtUtc,
                        Size = FormatFileSize(f.FileSize),
                        IsNew = f.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7)
                    })
                    .ToListAsync();

                ViewBag.RecentDownloads = recentDownloads;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading recent downloads for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load recent downloads at this time.";
                return View();
            }
        }
    }
}