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
    public class MaterialsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<MaterialsController> _logger;

        public MaterialsController(AppDbContext db, UserManager<User> userManager, ILogger<MaterialsController> logger)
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

                // Get student's enrolled subjects
                var enrolledSubjectIds = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Select(s => s.SubjectId)
                    .ToListAsync();

                // Get materials count
                var totalMaterials = await _db.CourseMaterials
                    .Where(m => m.IsActive && enrolledSubjectIds.Contains(m.SubjectId))
                    .CountAsync();

                var newMaterials = await _db.CourseMaterials
                    .Where(m => m.IsActive && enrolledSubjectIds.Contains(m.SubjectId) && m.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .CountAsync();

                var favoriteMaterials = await _db.MaterialFavorites
                    .Where(f => f.UserId == currentUser.Id)
                    .CountAsync();

                // Get recent materials
                var recentMaterials = await _db.CourseMaterials
                    .Where(m => m.IsActive && enrolledSubjectIds.Contains(m.SubjectId))
                    .Include(m => m.Subject)
                        .ThenInclude(s => s.Course)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Take(10)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Course = m.Subject != null && m.Subject.Course != null ? m.Subject.Course.Name : "Unknown",
                        Type = m.Type.ToString(),
                        UploadedDate = m.CreatedAtUtc,
                        Size = FormatFileSize(m.FileSize),
                        IsNew = m.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7)
                    })
                    .ToListAsync();

                // Get course stats
                var courseStats = await _db.CourseMaterials
                    .Where(m => m.IsActive && enrolledSubjectIds.Contains(m.SubjectId))
                    .Include(m => m.Subject)
                        .ThenInclude(s => s.Course)
                    .GroupBy(m => m.Subject.Course.Name)
                    .Select(g => new {
                        Course = g.Key,
                        MaterialCount = g.Count(),
                        NewCount = g.Count(m => m.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    })
                    .ToListAsync();

                var materialsOverview = new
                {
                    TotalMaterials = totalMaterials,
                    NewMaterials = newMaterials,
                    FavoriteMaterials = favoriteMaterials,
                    RecentMaterials = recentMaterials,
                    CourseStats = courseStats
                };

                ViewBag.MaterialsOverview = materialsOverview;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading materials overview for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load materials at this time.";
                ViewBag.MaterialsOverview = new { TotalMaterials = 0, NewMaterials = 0, FavoriteMaterials = 0, RecentMaterials = new List<object>(), CourseStats = new List<object>() };
                return View();
            }
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024:F1} KB";
            return $"{bytes / (1024 * 1024):F1} MB";
        }

        public async Task<IActionResult> ByCourse(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var subject = await _db.Subjects
                    .Include(s => s.Course)
                    .FirstOrDefaultAsync(s => s.Id == subjectId);

                if (subject == null)
                {
                    ViewBag.ErrorMessage = "Subject not found.";
                    return View();
                }

                var materials = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == subjectId)
                    .Include(m => m.Favorites.Where(f => f.UserId == currentUser.Id))
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Type = m.Type.ToString(),
                        Category = m.Category.ToString(),
                        UploadedDate = m.CreatedAtUtc,
                        Size = FormatFileSize(m.FileSize),
                        Downloads = m.DownloadCount,
                        IsFavorite = m.Favorites.Any()
                    })
                    .ToListAsync();

                var courseMaterials = new
                {
                    SubjectId = subjectId,
                    SubjectName = subject.Name,
                    CourseCode = subject.Code,
                    CourseName = subject.Course?.Name ?? "Unknown",
                    Materials = materials
                };

                ViewBag.CourseMaterials = courseMaterials;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading materials for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load course materials at this time.";
                ViewBag.CourseMaterials = new { Materials = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> Details(Guid materialId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real material details from database
                var material = await _db.CourseMaterials
                    .Where(m => m.Id == materialId && m.IsActive)
                    .Include(m => m.Subject)
                        .ThenInclude(s => s.Course)
                    .Include(m => m.UploadedBy)
                    .Include(m => m.Favorites.Where(f => f.UserId == currentUser.Id))
                    .FirstOrDefaultAsync();

                if (material == null)
                {
                    ViewBag.ErrorMessage = "Material not found.";
                    return View();
                }

                // Get related materials
                var relatedMaterials = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == material.SubjectId && m.Id != materialId)
                    .Take(3)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Type = m.Type.ToString()
                    })
                    .ToListAsync();

                var materialDetails = new
                {
                    Id = material.Id,
                    Title = material.Title,
                    Description = material.Description,
                    Course = material.Subject?.Course?.Name ?? "Unknown",
                    CourseCode = material.Subject?.Code ?? "Unknown",
                    Instructor = material.UploadedBy?.FirstName + " " + material.UploadedBy?.LastName ?? "Unknown",
                    Type = material.Type.ToString(),
                    Category = material.Category.ToString(),
                    FileFormat = material.FileFormat,
                    UploadedDate = material.CreatedAtUtc,
                    LastModified = material.UpdatedAtUtc ?? material.CreatedAtUtc,
                    Size = FormatFileSize(material.FileSize),
                    Downloads = material.DownloadCount,
                    Views = material.ViewCount,
                    Rating = 4.7, // This would come from a rating system
                    RatingCount = 23, // This would come from a rating system
                    IsFavorite = material.Favorites.Any(),
                    Tags = material.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries),
                    RelatedMaterials = relatedMaterials
                };

                ViewBag.Material = materialDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading material details for material {MaterialId}", materialId);
                ViewBag.ErrorMessage = "Unable to load material details at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Download(Guid materialId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get material from database
                var material = await _db.CourseMaterials
                    .FirstOrDefaultAsync(m => m.Id == materialId && m.IsActive);

                if (material == null)
                {
                    TempData["ErrorMessage"] = "Material not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Update download count and view count
                material.DownloadCount++;
                material.ViewCount++;
                material.UpdatedAtUtc = DateTime.UtcNow;

                await _db.SaveChangesAsync();

                _logger.LogInformation("Material {MaterialId} downloaded by user {UserId}", materialId, currentUser.Id);

                // Return actual file
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", material.FilePath);
                if (!System.IO.File.Exists(filePath))
                {
                    TempData["ErrorMessage"] = "File not found on server.";
                    return RedirectToAction(nameof(Index));
                }

                return PhysicalFile(filePath, GetContentType(material.FileFormat), material.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading material {MaterialId}", materialId);
                TempData["ErrorMessage"] = "Unable to download material at this time.";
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
                "mp4" => "video/mp4",
                "mp3" => "audio/mpeg",
                "zip" => "application/zip",
                "txt" => "text/plain",
                _ => "application/octet-stream"
            };
        }

        public async Task<IActionResult> Videos(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real video materials from database
                var videos = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == subjectId && m.Type == MaterialType.Video)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Duration = "25:30", // This would come from video metadata
                        Thumbnail = "/images/video-thumb-default.jpg", // This would be stored in database
                        UploadedDate = m.CreatedAtUtc,
                        Views = m.ViewCount,
                        IsWatched = false // This would come from user's watch history
                    })
                    .ToListAsync();

                ViewBag.Videos = videos;
                ViewBag.SubjectId = subjectId;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading videos for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load videos at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Documents(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real document materials from database
                var documents = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == subjectId && m.Type == MaterialType.Document)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Type = m.FileFormat,
                        Size = FormatFileSize(m.FileSize),
                        UploadedDate = m.CreatedAtUtc,
                        Downloads = m.DownloadCount,
                        Category = m.Category.ToString()
                    })
                    .ToListAsync();

                ViewBag.Documents = documents;
                ViewBag.SubjectId = subjectId;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading documents for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load documents at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Presentations(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real presentation materials from database
                var presentations = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == subjectId && m.Type == MaterialType.Presentation)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Slides = 45, // This would come from presentation metadata
                        Size = FormatFileSize(m.FileSize),
                        UploadedDate = m.CreatedAtUtc,
                        Downloads = m.DownloadCount,
                        Topic = m.Category.ToString()
                    })
                    .ToListAsync();

                ViewBag.Presentations = presentations;
                ViewBag.SubjectId = subjectId;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading presentations for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load presentations at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Labs(Guid subjectId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get real lab materials from database
                var labs = await _db.CourseMaterials
                    .Where(m => m.IsActive && m.SubjectId == subjectId && m.Category == MaterialCategory.LabManual)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Objective = m.Description.Length > 100 ? m.Description.Substring(0, 100) + "..." : m.Description,
                        Difficulty = "Intermediate", // This would come from lab metadata
                        EstimatedTime = "2 hours", // This would come from lab metadata
                        DueDate = DateTime.UtcNow.AddDays(7), // This would come from assignment due dates
                        Status = "Pending" // This would come from student's submission status
                    })
                    .ToListAsync();

                ViewBag.Labs = labs;
                ViewBag.SubjectId = subjectId;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading labs for subject {SubjectId}", subjectId);
                ViewBag.ErrorMessage = "Unable to load lab materials at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(Guid materialId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var existingRead = await _db.MaterialReads
                    .FirstOrDefaultAsync(r => r.MaterialId == materialId && r.UserId == currentUser.Id);

                if (existingRead == null)
                {
                    var materialRead = new MaterialRead
                    {
                        MaterialId = materialId,
                        UserId = currentUser.Id,
                        ReadAt = DateTime.UtcNow
                    };
                    _db.MaterialReads.Add(materialRead);
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("Material {MaterialId} marked as read by {UserId}", materialId, currentUser.Id);
                }

                return Json(new { success = true, message = "Material marked as read" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking material {MaterialId} as read", materialId);
                return Json(new { success = false, message = "Failed to mark material as read" });
            }
        }

        public async Task<IActionResult> Recent()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var enrolledSubjectIds = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .Select(s => s.SubjectId)
                    .ToListAsync();

                var recentMaterials = await _db.CourseMaterials
                    .Where(m => m.IsActive && enrolledSubjectIds.Contains(m.SubjectId))
                    .Include(m => m.Subject)
                        .ThenInclude(s => s.Course)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Take(20)
                    .Select(m => new {
                        Id = m.Id,
                        Title = m.Title,
                        Course = m.Subject != null && m.Subject.Course != null ? m.Subject.Course.Name : "Unknown",
                        Type = m.Type.ToString(),
                        UploadedDate = m.CreatedAtUtc,
                        Size = FormatFileSize(m.FileSize),
                        IsNew = m.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7)
                    })
                    .ToListAsync();

                ViewBag.RecentMaterials = recentMaterials;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading recent materials for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load recent materials at this time.";
                ViewBag.RecentMaterials = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Favorites()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var favoriteMaterials = await _db.MaterialFavorites
                    .Where(f => f.UserId == currentUser.Id)
                    .Include(f => f.Material)
                        .ThenInclude(m => m.Subject)
                            .ThenInclude(s => s.Course)
                    .OrderByDescending(f => f.CreatedAtUtc)
                    .Select(f => new {
                        Id = f.Material.Id,
                        Title = f.Material.Title,
                        Course = f.Material.Subject != null && f.Material.Subject.Course != null ? f.Material.Subject.Course.Name : "Unknown",
                        Type = f.Material.Type.ToString(),
                        AddedToFavorites = f.CreatedAtUtc,
                        Size = FormatFileSize(f.Material.FileSize),
                        Downloads = f.Material.DownloadCount
                    })
                    .ToListAsync();

                ViewBag.FavoriteMaterials = favoriteMaterials;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading favorite materials for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load favorite materials at this time.";
                ViewBag.FavoriteMaterials = new List<object>();
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleFavorite(Guid materialId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var existingFavorite = await _db.MaterialFavorites
                    .FirstOrDefaultAsync(f => f.MaterialId == materialId && f.UserId == currentUser.Id);

                var isFavorite = false;
                if (existingFavorite == null)
                {
                    var favorite = new MaterialFavorite
                    {
                        MaterialId = materialId,
                        UserId = currentUser.Id
                    };
                    _db.MaterialFavorites.Add(favorite);
                    isFavorite = true;
                }
                else
                {
                    _db.MaterialFavorites.Remove(existingFavorite);
                    isFavorite = false;
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation("Material {MaterialId} favorite toggled by {UserId} to {IsFavorite}", materialId, currentUser.Id, isFavorite);

                return Json(new { success = true, isFavorite, message = isFavorite ? "Added to favorites" : "Removed from favorites" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling favorite for material {MaterialId}", materialId);
                return Json(new { success = false, message = "Failed to update favorite status" });
            }
        }
    }
}