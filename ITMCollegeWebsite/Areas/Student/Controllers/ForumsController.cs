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
    public class ForumsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<ForumsController> _logger;

        public ForumsController(AppDbContext db, UserManager<User> userManager, ILogger<ForumsController> logger)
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

                var categories = await _db.ForumCategories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Name)
                    .Select(c => new {
                        Id = c.Id,
                        Name = c.Name,
                        Description = c.Description,
                        TopicCount = c.Topics.Count(t => t.IsActive),
                        PostCount = c.Topics.Where(t => t.IsActive).SelectMany(t => t.Posts).Count(p => p.IsActive),
                        LastPost = c.Topics.Where(t => t.IsActive).Max(t => (DateTime?)t.LastReplyAt),
                        Icon = c.Icon
                    })
                    .ToListAsync();

                var totalTopics = await _db.ForumTopics.CountAsync(t => t.IsActive);
                var totalPosts = await _db.ForumPosts.CountAsync(p => p.IsActive);
                var activeUsers = await _db.Users.CountAsync(u => u.LastLoginAt >= DateTime.UtcNow.AddDays(-30));

                var recentTopics = await _db.ForumTopics
                    .Where(t => t.IsActive)
                    .Include(t => t.Author)
                    .Include(t => t.Category)
                    .Include(t => t.Posts.Where(p => p.IsActive))
                    .OrderByDescending(t => t.LastReplyAt)
                    .Take(10)
                    .Select(t => new {
                        Id = t.Id,
                        Title = t.Title,
                        Author = t.Author != null ? $"{t.Author.FirstName} {t.Author.LastName}" : "Unknown",
                        Category = t.Category != null ? t.Category.Name : "Unknown",
                        Replies = t.Posts.Count(),
                        LastReply = t.LastReplyAt,
                        IsHot = t.Posts.Count() > 10 || t.ViewCount > 100
                    })
                    .ToListAsync();

                var forumData = new
                {
                    Categories = categories,
                    Stats = new
                    {
                        TotalTopics = totalTopics,
                        TotalPosts = totalPosts,
                        ActiveUsers = activeUsers,
                        OnlineUsers = 0
                    },
                    RecentTopics = recentTopics
                };

                ViewBag.ForumData = forumData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading forum index for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load forum at this time.";
                ViewBag.ForumData = new { Categories = new List<object>(), Stats = new { TotalTopics = 0, TotalPosts = 0, ActiveUsers = 0, OnlineUsers = 0 }, RecentTopics = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> Category(Guid categoryId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var category = await _db.ForumCategories
                    .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

                if (category == null)
                {
                    ViewBag.ErrorMessage = "Category not found.";
                    return View();
                }

                var topics = await _db.ForumTopics
                    .Where(t => t.CategoryId == categoryId && t.IsActive)
                    .Include(t => t.Author)
                    .Include(t => t.Posts.Where(p => p.IsActive))
                    .OrderByDescending(t => t.IsSticky)
                    .ThenByDescending(t => t.LastReplyAt)
                    .Select(t => new {
                        Id = t.Id,
                        Title = t.Title,
                        Author = t.Author != null ? $"{t.Author.FirstName} {t.Author.LastName}" : "Unknown",
                        AuthorAvatar = "/images/default-avatar.png",
                        CreatedDate = t.CreatedAtUtc,
                        Replies = t.Posts.Count(),
                        Views = t.ViewCount,
                        LastReply = t.LastReplyAt,
                        LastReplyBy = t.LastReplyBy,
                        IsSticky = t.IsSticky,
                        IsLocked = t.IsLocked
                    })
                    .ToListAsync();

                var categoryData = new
                {
                    CategoryId = categoryId,
                    CategoryName = category.Name,
                    Description = category.Description,
                    Topics = topics
                };

                ViewBag.CategoryData = categoryData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading forum category {CategoryId}", categoryId);
                ViewBag.ErrorMessage = "Unable to load category at this time.";
                ViewBag.CategoryData = new { CategoryId = categoryId, CategoryName = "", Description = "", Topics = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> Topic(Guid topicId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var topic = await _db.ForumTopics
                    .Include(t => t.Category)
                    .Include(t => t.Author)
                    .Include(t => t.Subscriptions.Where(s => s.UserId == currentUser.Id))
                    .FirstOrDefaultAsync(t => t.Id == topicId && t.IsActive);

                if (topic == null)
                {
                    ViewBag.ErrorMessage = "Topic not found.";
                    return View();
                }

                // Increment view count
                topic.ViewCount++;
                await _db.SaveChangesAsync();

                var posts = await _db.ForumPosts
                    .Where(p => p.TopicId == topicId && p.IsActive)
                    .Include(p => p.Author)
                    .Include(p => p.Likes.Where(l => l.UserId == currentUser.Id))
                    .OrderBy(p => p.CreatedAtUtc)
                    .Select(p => new {
                        Id = p.Id,
                        Author = p.Author != null ? $"{p.Author.FirstName} {p.Author.LastName}" : "Unknown",
                        AuthorAvatar = "/images/default-avatar.png",
                        PostDate = p.CreatedAtUtc,
                        Content = p.Content,
                        Likes = p.LikeCount,
                        IsAuthor = p.AuthorId == currentUser.Id,
                        IsLiked = p.Likes.Any()
                    })
                    .ToListAsync();

                var topicData = new
                {
                    TopicId = topicId,
                    Title = topic.Title,
                    Category = topic.Category?.Name ?? "Unknown",
                    Author = topic.Author != null ? $"{topic.Author.FirstName} {topic.Author.LastName}" : "Unknown",
                    CreatedDate = topic.CreatedAtUtc,
                    Views = topic.ViewCount,
                    IsSubscribed = topic.Subscriptions.Any(s => s.IsActive),
                    Posts = posts
                };

                ViewBag.TopicData = topicData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading forum topic {TopicId}", topicId);
                ViewBag.ErrorMessage = "Unable to load topic at this time.";
                ViewBag.TopicData = new { TopicId = topicId, Title = "", Category = "", Author = "", Posts = new List<object>() };
                return View();
            }
        }

        public async Task<IActionResult> CreateTopic(Guid categoryId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var category = await _db.ForumCategories
                    .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

                if (category == null)
                {
                    ViewBag.ErrorMessage = "Category not found.";
                    return View();
                }

                ViewBag.CategoryId = categoryId;
                ViewBag.CategoryName = category.Name;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create topic form for category {CategoryId}", categoryId);
                ViewBag.ErrorMessage = "Unable to load create topic form at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateTopic(Guid categoryId, string title, string content)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
                {
                    TempData["ErrorMessage"] = "Please provide both title and content for the topic.";
                    return RedirectToAction(nameof(CreateTopic), new { categoryId });
                }

                var category = await _db.ForumCategories
                    .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

                if (category == null)
                {
                    TempData["ErrorMessage"] = "Category not found.";
                    return RedirectToAction(nameof(Index));
                }

                var topic = new ForumTopic
                {
                    Title = title.Trim(),
                    Content = content.Trim(),
                    CategoryId = categoryId,
                    AuthorId = currentUser.Id,
                    LastReplyAt = DateTime.UtcNow,
                    LastReplyBy = $"{currentUser.FirstName} {currentUser.LastName}"
                };

                _db.ForumTopics.Add(topic);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Topic '{Title}' created by user {UserId} in category {CategoryId}", title, currentUser.Id, categoryId);

                TempData["SuccessMessage"] = "Topic created successfully!";
                return RedirectToAction(nameof(Topic), new { topicId = topic.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating topic in category {CategoryId}", categoryId);
                TempData["ErrorMessage"] = "Failed to create topic. Please try again.";
                return RedirectToAction(nameof(CreateTopic), new { categoryId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Reply(Guid topicId, string replyContent)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(replyContent))
                {
                    TempData["ErrorMessage"] = "Reply content cannot be empty.";
                    return RedirectToAction(nameof(Topic), new { topicId });
                }

                var topic = await _db.ForumTopics
                    .FirstOrDefaultAsync(t => t.Id == topicId && t.IsActive);

                if (topic == null)
                {
                    TempData["ErrorMessage"] = "Topic not found.";
                    return RedirectToAction(nameof(Index));
                }

                var post = new ForumPost
                {
                    TopicId = topicId,
                    AuthorId = currentUser.Id,
                    Content = replyContent.Trim()
                };

                _db.ForumPosts.Add(post);

                // Update topic last reply info
                topic.LastReplyAt = DateTime.UtcNow;
                topic.LastReplyBy = $"{currentUser.FirstName} {currentUser.LastName}";

                await _db.SaveChangesAsync();

                _logger.LogInformation("Reply added to topic {TopicId} by user {UserId}", topicId, currentUser.Id);

                TempData["SuccessMessage"] = "Reply added successfully!";
                return RedirectToAction(nameof(Topic), new { topicId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding reply to topic {TopicId}", topicId);
                TempData["ErrorMessage"] = "Failed to add reply. Please try again.";
                return RedirectToAction(nameof(Topic), new { topicId });
            }
        }

        public async Task<IActionResult> MyTopics()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var userTopics = await _db.ForumTopics
                    .Where(t => t.AuthorId == currentUser.Id && t.IsActive)
                    .Include(t => t.Category)
                    .Include(t => t.Posts.Where(p => p.IsActive))
                    .OrderByDescending(t => t.CreatedAtUtc)
                    .Select(t => new {
                        Id = t.Id,
                        Title = t.Title,
                        Category = t.Category != null ? t.Category.Name : "Unknown",
                        CreatedDate = t.CreatedAtUtc,
                        Replies = t.Posts.Count(),
                        Views = t.ViewCount,
                        LastReply = t.LastReplyAt
                    })
                    .ToListAsync();

                ViewBag.UserTopics = userTopics;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user topics for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load your topics at this time.";
                ViewBag.UserTopics = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> MyPosts()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var userPosts = await _db.ForumPosts
                    .Where(p => p.AuthorId == currentUser.Id && p.IsActive)
                    .Include(p => p.Topic)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .Select(p => new {
                        Id = p.Id,
                        TopicTitle = p.Topic != null ? p.Topic.Title : "Unknown",
                        PostContent = p.Content.Length > 100 ? p.Content.Substring(0, 100) + "..." : p.Content,
                        PostDate = p.CreatedAtUtc,
                        Likes = p.LikeCount,
                        TopicId = p.TopicId
                    })
                    .ToListAsync();

                ViewBag.UserPosts = userPosts;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user posts for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load your posts at this time.";
                ViewBag.UserPosts = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Search(string query)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var searchResults = new List<object>();

                if (!string.IsNullOrWhiteSpace(query))
                {
                    // Search topics
                    var topicResults = await _db.ForumTopics
                        .Where(t => t.IsActive && (t.Title.Contains(query) || t.Content.Contains(query)))
                        .Include(t => t.Author)
                        .Include(t => t.Category)
                        .Select(t => new {
                            Id = t.Id,
                            Title = t.Title,
                            Content = t.Content.Length > 100 ? t.Content.Substring(0, 100) + "..." : t.Content,
                            Author = t.Author != null ? $"{t.Author.FirstName} {t.Author.LastName}" : "Unknown",
                            Category = t.Category != null ? t.Category.Name : "Unknown",
                            Date = t.CreatedAtUtc,
                            Type = "Topic"
                        })
                        .Take(10)
                        .ToListAsync();

                    // Search posts
                    var postResults = await _db.ForumPosts
                        .Where(p => p.IsActive && p.Content.Contains(query))
                        .Include(p => p.Author)
                        .Include(p => p.Topic)
                            .ThenInclude(t => t.Category)
                        .Select(p => new {
                            Id = p.Id,
                            Title = p.Topic != null ? p.Topic.Title : "Unknown",
                            Content = p.Content.Length > 100 ? p.Content.Substring(0, 100) + "..." : p.Content,
                            Author = p.Author != null ? $"{p.Author.FirstName} {p.Author.LastName}" : "Unknown",
                            Category = p.Topic != null && p.Topic.Category != null ? p.Topic.Category.Name : "Unknown",
                            Date = p.CreatedAtUtc,
                            Type = "Post"
                        })
                        .Take(10)
                        .ToListAsync();

                    searchResults.AddRange(topicResults);
                    searchResults.AddRange(postResults);
                    searchResults = searchResults.OrderByDescending(r => ((dynamic)r).Date).ToList();
                }

                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = searchResults;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching forum with query {Query}", query);
                ViewBag.ErrorMessage = "Unable to perform search at this time.";
                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = new List<object>();
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> LikePost(Guid postId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var post = await _db.ForumPosts
                    .FirstOrDefaultAsync(p => p.Id == postId && p.IsActive);

                if (post == null)
                    return Json(new { success = false, message = "Post not found" });

                var existingLike = await _db.ForumLikes
                    .FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == currentUser.Id);

                if (existingLike != null)
                {
                    // Unlike
                    _db.ForumLikes.Remove(existingLike);
                    post.LikeCount = Math.Max(0, post.LikeCount - 1);
                }
                else
                {
                    // Like
                    var like = new ForumLike
                    {
                        PostId = postId,
                        UserId = currentUser.Id
                    };
                    _db.ForumLikes.Add(like);
                    post.LikeCount++;
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation("Post {PostId} like toggled by user {UserId}", postId, currentUser.Id);

                return Json(new { success = true, message = "Post like updated", newLikeCount = post.LikeCount, isLiked = existingLike == null });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error liking post {PostId}", postId);
                return Json(new { success = false, message = "Failed to update like" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ReportPost(Guid postId, string reason)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var post = await _db.ForumPosts
                    .FirstOrDefaultAsync(p => p.Id == postId && p.IsActive);

                if (post == null)
                    return Json(new { success = false, message = "Post not found" });

                var existingReport = await _db.ForumReports
                    .FirstOrDefaultAsync(r => r.PostId == postId && r.ReportedById == currentUser.Id);

                if (existingReport != null)
                    return Json(new { success = false, message = "You have already reported this post" });

                var report = new ForumReport
                {
                    PostId = postId,
                    ReportedById = currentUser.Id,
                    Reason = reason?.Trim() ?? "No reason provided",
                    Status = ReportStatus.Pending
                };

                _db.ForumReports.Add(report);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Post {PostId} reported by user {UserId} for reason: {Reason}", postId, currentUser.Id, reason);

                return Json(new { success = true, message = "Post reported successfully. Thank you for helping maintain forum quality." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reporting post {PostId}", postId);
                return Json(new { success = false, message = "Failed to report post" });
            }
        }

        public async Task<IActionResult> Popular()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var popularTopics = await _db.ForumTopics
                    .Where(t => t.IsActive)
                    .Include(t => t.Author)
                    .Include(t => t.Category)
                    .Include(t => t.Posts.Where(p => p.IsActive))
                    .OrderByDescending(t => t.ViewCount + (t.Posts.Count() * 5))
                    .Take(20)
                    .Select(t => new {
                        Id = t.Id,
                        Title = t.Title,
                        Author = t.Author != null ? $"{t.Author.FirstName} {t.Author.LastName}" : "Unknown",
                        Replies = t.Posts.Count(),
                        Views = t.ViewCount,
                        Likes = t.Posts.Sum(p => p.LikeCount),
                        Category = t.Category != null ? t.Category.Name : "Unknown"
                    })
                    .ToListAsync();

                ViewBag.PopularTopics = popularTopics;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading popular topics for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load popular topics at this time.";
                ViewBag.PopularTopics = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Recent()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var recentTopics = await _db.ForumTopics
                    .Where(t => t.IsActive)
                    .Include(t => t.Author)
                    .Include(t => t.Category)
                    .Include(t => t.Posts.Where(p => p.IsActive))
                    .OrderByDescending(t => t.CreatedAtUtc)
                    .Take(20)
                    .Select(t => new {
                        Id = t.Id,
                        Title = t.Title,
                        Author = t.Author != null ? $"{t.Author.FirstName} {t.Author.LastName}" : "Unknown",
                        CreatedDate = t.CreatedAtUtc,
                        Replies = t.Posts.Count(),
                        Category = t.Category != null ? t.Category.Name : "Unknown"
                    })
                    .ToListAsync();

                ViewBag.RecentTopics = recentTopics;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading recent topics for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load recent topics at this time.";
                ViewBag.RecentTopics = new List<object>();
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Subscribe(Guid topicId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                var topic = await _db.ForumTopics
                    .FirstOrDefaultAsync(t => t.Id == topicId && t.IsActive);

                if (topic == null)
                    return Json(new { success = false, message = "Topic not found" });

                var existingSubscription = await _db.ForumSubscriptions
                    .FirstOrDefaultAsync(s => s.TopicId == topicId && s.UserId == currentUser.Id);

                if (existingSubscription != null)
                {
                    // Toggle subscription
                    existingSubscription.IsActive = !existingSubscription.IsActive;
                    var message = existingSubscription.IsActive ? "Successfully subscribed to topic notifications" : "Successfully unsubscribed from topic notifications";

                    await _db.SaveChangesAsync();
                    _logger.LogInformation("User {UserId} subscription toggled for topic {TopicId}", currentUser.Id, topicId);

                    return Json(new { success = true, message = message, isSubscribed = existingSubscription.IsActive });
                }
                else
                {
                    // Create new subscription
                    var subscription = new ForumSubscription
                    {
                        TopicId = topicId,
                        UserId = currentUser.Id,
                        IsActive = true,
                        EmailNotifications = true
                    };

                    _db.ForumSubscriptions.Add(subscription);
                    await _db.SaveChangesAsync();

                    _logger.LogInformation("User {UserId} subscribed to topic {TopicId}", currentUser.Id, topicId);
                    return Json(new { success = true, message = "Successfully subscribed to topic notifications", isSubscribed = true });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error subscribing to topic {TopicId}", topicId);
                return Json(new { success = false, message = "Failed to subscribe to topic" });
            }
        }
    }
}