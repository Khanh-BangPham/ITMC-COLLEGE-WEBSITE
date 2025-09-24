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
    public class AnnouncementsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<AnnouncementsController> _logger;

        public AnnouncementsController(AppDbContext db, UserManager<User> userManager, ILogger<AnnouncementsController> logger)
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

                var announcements = await _db.Announcements
                    .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow))
                    .Include(a => a.PostedBy)
                    .Include(a => a.ReadByUsers.Where(r => r.UserId == currentUser.Id))
                    .OrderByDescending(a => a.IsSticky)
                    .ThenByDescending(a => a.Priority)
                    .ThenByDescending(a => a.CreatedAtUtc)
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Content = a.Content.Length > 200 ? a.Content.Substring(0, 200) + "..." : a.Content,
                        Category = a.Category.ToString(),
                        Date = a.CreatedAtUtc,
                        IsImportant = a.Priority == AnnouncementPriority.High || a.Priority == AnnouncementPriority.Urgent,
                        IsRead = a.ReadByUsers.Any(),
                        PostedBy = a.PostedBy != null ? (a.PostedBy.FirstName + " " + a.PostedBy.LastName) : "System",
                        IsSticky = a.IsSticky,
                        Priority = a.Priority.ToString()
                    })
                    .Take(50)
                    .ToListAsync();

                var unreadCount = await _db.Announcements
                    .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow))
                    .Where(a => !a.ReadByUsers.Any(r => r.UserId == currentUser.Id))
                    .CountAsync();

                ViewBag.Announcements = announcements;
                ViewBag.UnreadCount = unreadCount;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading announcements for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load announcements at this time.";
                ViewBag.Announcements = new List<object>();
                ViewBag.UnreadCount = 0;
                return View();
            }
        }

        public async Task<IActionResult> Details(Guid announcementId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var announcement = await _db.Announcements
                    .Where(a => a.Id == announcementId && a.IsActive)
                    .Include(a => a.PostedBy)
                    .Include(a => a.ReadByUsers)
                    .FirstOrDefaultAsync();

                if (announcement == null)
                {
                    ViewBag.ErrorMessage = "Announcement not found.";
                    return View();
                }

                // Mark as read if not already read
                var existingRead = await _db.AnnouncementReads
                    .FirstOrDefaultAsync(ar => ar.AnnouncementId == announcementId && ar.UserId == currentUser.Id);

                if (existingRead == null)
                {
                    var announcementRead = new AnnouncementRead
                    {
                        AnnouncementId = announcementId,
                        UserId = currentUser.Id,
                        ReadAt = DateTime.UtcNow
                    };
                    _db.AnnouncementReads.Add(announcementRead);
                    await _db.SaveChangesAsync();
                }

                var announcementData = new
                {
                    Id = announcement.Id,
                    Title = announcement.Title,
                    Content = announcement.Content,
                    Category = announcement.Category.ToString(),
                    Date = announcement.CreatedAtUtc,
                    IsImportant = announcement.Priority == AnnouncementPriority.High || announcement.Priority == AnnouncementPriority.Urgent,
                    PostedBy = announcement.PostedBy != null ? (announcement.PostedBy.FirstName + " " + announcement.PostedBy.LastName) : "System",
                    PostedByEmail = announcement.PostedBy?.Email ?? "system@itmcollege.edu",
                    ReadCount = announcement.ReadByUsers.Count,
                    Priority = announcement.Priority.ToString(),
                    IsSticky = announcement.IsSticky,
                    ExpiresAt = announcement.ExpiresAt,
                    AttachmentPath = announcement.AttachmentPath,
                    ImagePath = announcement.ImagePath
                };

                ViewBag.Announcement = announcementData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading announcement details for announcement {AnnouncementId}", announcementId);
                ViewBag.ErrorMessage = "Unable to load announcement details at this time.";
                return View();
            }
        }

        public async Task<IActionResult> ByCategory(string category)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var query = _db.Announcements
                    .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow))
                    .Include(a => a.PostedBy)
                    .Include(a => a.ReadByUsers.Where(r => r.UserId == currentUser.Id))
                    .AsQueryable();

                if (!string.IsNullOrEmpty(category) && Enum.TryParse<AnnouncementCategory>(category, true, out var categoryEnum))
                {
                    query = query.Where(a => a.Category == categoryEnum);
                }

                var announcements = await query
                    .OrderByDescending(a => a.IsSticky)
                    .ThenByDescending(a => a.Priority)
                    .ThenByDescending(a => a.CreatedAtUtc)
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Content = a.Content.Length > 200 ? a.Content.Substring(0, 200) + "..." : a.Content,
                        Category = a.Category.ToString(),
                        Date = a.CreatedAtUtc,
                        IsImportant = a.Priority == AnnouncementPriority.High || a.Priority == AnnouncementPriority.Urgent,
                        IsRead = a.ReadByUsers.Any(),
                        PostedBy = a.PostedBy != null ? (a.PostedBy.FirstName + " " + a.PostedBy.LastName) : "System"
                    })
                    .Take(50)
                    .ToListAsync();

                ViewBag.Announcements = announcements;
                ViewBag.Category = category;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading announcements by category {Category}", category);
                ViewBag.ErrorMessage = "Unable to load announcements at this time.";
                ViewBag.Announcements = new List<object>();
                ViewBag.Category = category;
                return View();
            }
        }

        public async Task<IActionResult> Academic()
        {
            return await ByCategory("Academic");
        }

        public async Task<IActionResult> Events()
        {
            return await ByCategory("Events");
        }

        public async Task<IActionResult> Administrative()
        {
            return await ByCategory("Administrative");
        }

        public async Task<IActionResult> Emergency()
        {
            return await ByCategory("Emergency");
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(Guid announcementId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var existingRead = await _db.AnnouncementReads
                    .FirstOrDefaultAsync(ar => ar.AnnouncementId == announcementId && ar.UserId == currentUser.Id);

                if (existingRead == null)
                {
                    var announcementRead = new AnnouncementRead
                    {
                        AnnouncementId = announcementId,
                        UserId = currentUser.Id,
                        ReadAt = DateTime.UtcNow
                    };
                    _db.AnnouncementReads.Add(announcementRead);
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("Announcement {AnnouncementId} marked as read by {UserId}", announcementId, currentUser.Id);
                }

                return Json(new { success = true, message = "Announcement marked as read" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking announcement {AnnouncementId} as read", announcementId);
                return Json(new { success = false, message = "Failed to mark announcement as read" });
            }
        }

        public async Task<IActionResult> Unread()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var unreadAnnouncements = await _db.Announcements
                    .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow))
                    .Where(a => !a.ReadByUsers.Any(r => r.UserId == currentUser.Id))
                    .Include(a => a.PostedBy)
                    .OrderByDescending(a => a.IsSticky)
                    .ThenByDescending(a => a.Priority)
                    .ThenByDescending(a => a.CreatedAtUtc)
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Content = a.Content.Length > 200 ? a.Content.Substring(0, 200) + "..." : a.Content,
                        Category = a.Category.ToString(),
                        Date = a.CreatedAtUtc,
                        IsImportant = a.Priority == AnnouncementPriority.High || a.Priority == AnnouncementPriority.Urgent,
                        PostedBy = a.PostedBy != null ? (a.PostedBy.FirstName + " " + a.PostedBy.LastName) : "System"
                    })
                    .Take(50)
                    .ToListAsync();

                ViewBag.UnreadAnnouncements = unreadAnnouncements;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading unread announcements for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load unread announcements at this time.";
                ViewBag.UnreadAnnouncements = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Archive()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var cutoffDate = DateTime.UtcNow.AddDays(-30);
                var archivedAnnouncements = await _db.Announcements
                    .Where(a => a.IsActive && (a.ExpiresAt < DateTime.UtcNow || a.CreatedAtUtc < cutoffDate))
                    .Include(a => a.PostedBy)
                    .OrderByDescending(a => a.CreatedAtUtc)
                    .Select(a => new {
                        Id = a.Id,
                        Title = a.Title,
                        Content = a.Content.Length > 200 ? a.Content.Substring(0, 200) + "..." : a.Content,
                        Category = a.Category.ToString(),
                        Date = a.CreatedAtUtc,
                        PostedBy = a.PostedBy != null ? (a.PostedBy.FirstName + " " + a.PostedBy.LastName) : "System"
                    })
                    .Take(100)
                    .ToListAsync();

                ViewBag.ArchivedAnnouncements = archivedAnnouncements;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading archived announcements for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load archived announcements at this time.";
                ViewBag.ArchivedAnnouncements = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Search(string query)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var searchResults = new List<dynamic>();

                if (!string.IsNullOrWhiteSpace(query))
                {
                    searchResults = (await _db.Announcements
                        .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow))
                        .Where(a => a.Title.Contains(query) || a.Content.Contains(query))
                        .Include(a => a.PostedBy)
                        .Include(a => a.ReadByUsers.Where(r => r.UserId == currentUser.Id))
                        .OrderByDescending(a => a.IsSticky)
                        .ThenByDescending(a => a.Priority)
                        .ThenByDescending(a => a.CreatedAtUtc)
                        .Select(a => new {
                            Id = a.Id,
                            Title = a.Title,
                            Content = a.Content.Length > 200 ? a.Content.Substring(0, 200) + "..." : a.Content,
                            Category = a.Category.ToString(),
                            Date = a.CreatedAtUtc,
                            IsImportant = a.Priority == AnnouncementPriority.High || a.Priority == AnnouncementPriority.Urgent,
                            IsRead = a.ReadByUsers.Any(),
                            PostedBy = a.PostedBy != null ? (a.PostedBy.FirstName + " " + a.PostedBy.LastName) : "System"
                        })
                        .Take(50)
                        .ToListAsync()).Cast<dynamic>().ToList();
                }

                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = searchResults;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching announcements with query {Query}", query);
                ViewBag.ErrorMessage = "Unable to perform search at this time.";
                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = new List<object>();
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Subscribe(string category)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                if (!Enum.TryParse<AnnouncementCategory>(category, true, out var categoryEnum))
                {
                    return Json(new { success = false, message = "Invalid category" });
                }

                var existingSubscription = await _db.AnnouncementSubscriptions
                    .FirstOrDefaultAsync(s => s.UserId == currentUser.Id && s.Category == categoryEnum);

                if (existingSubscription == null)
                {
                    var subscription = new AnnouncementSubscription
                    {
                        UserId = currentUser.Id,
                        Category = categoryEnum,
                        IsActive = true,
                        EmailNotification = true,
                        PushNotification = false
                    };
                    _db.AnnouncementSubscriptions.Add(subscription);
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("User {UserId} subscribed to {Category} announcements", currentUser.Id, category);
                }
                else if (!existingSubscription.IsActive)
                {
                    existingSubscription.IsActive = true;
                    existingSubscription.UpdatedAtUtc = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }

                return Json(new { success = true, message = $"Successfully subscribed to {category} announcements" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error subscribing to category {Category}", category);
                return Json(new { success = false, message = "Failed to subscribe to announcements" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Unsubscribe(string category)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                if (!Enum.TryParse<AnnouncementCategory>(category, true, out var categoryEnum))
                {
                    return Json(new { success = false, message = "Invalid category" });
                }

                var subscription = await _db.AnnouncementSubscriptions
                    .FirstOrDefaultAsync(s => s.UserId == currentUser.Id && s.Category == categoryEnum);

                if (subscription != null)
                {
                    subscription.IsActive = false;
                    subscription.UpdatedAtUtc = DateTime.UtcNow;
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("User {UserId} unsubscribed from {Category} announcements", currentUser.Id, category);
                }

                return Json(new { success = true, message = $"Successfully unsubscribed from {category} announcements" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unsubscribing from category {Category}", category);
                return Json(new { success = false, message = "Failed to unsubscribe from announcements" });
            }
        }
    }
}