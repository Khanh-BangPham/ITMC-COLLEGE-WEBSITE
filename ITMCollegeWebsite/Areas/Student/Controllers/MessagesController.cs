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
    public class MessagesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<MessagesController> _logger;

        public MessagesController(AppDbContext db, UserManager<User> userManager, ILogger<MessagesController> logger)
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

                // Get message statistics
                var totalInbox = await _db.Messages
                    .CountAsync(m => m.RecipientId == currentUser.Id && !m.RecipientDeleted);

                var unreadCount = await _db.Messages
                    .CountAsync(m => m.RecipientId == currentUser.Id && !m.IsRead && !m.RecipientDeleted);

                var totalSent = await _db.Messages
                    .CountAsync(m => m.SenderId == currentUser.Id && !m.SenderDeleted);

                var totalArchived = await _db.Messages
                    .CountAsync(m => (m.RecipientId == currentUser.Id && m.RecipientArchived) ||
                                    (m.SenderId == currentUser.Id && m.SenderArchived));

                // Get recent messages
                var recentMessages = await _db.Messages
                    .Where(m => m.RecipientId == currentUser.Id && !m.RecipientDeleted)
                    .Include(m => m.Sender)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Take(5)
                    .Select(m => new {
                        Id = m.Id,
                        From = $"{m.Sender.FirstName} {m.Sender.LastName}",
                        Subject = m.Subject,
                        Date = m.CreatedAtUtc,
                        IsRead = m.IsRead,
                        IsImportant = m.Priority == MessagePriority.High || m.Priority == MessagePriority.Urgent
                    })
                    .ToListAsync();

                var messageStats = new
                {
                    UnreadCount = unreadCount,
                    TotalInbox = totalInbox,
                    TotalSent = totalSent,
                    TotalArchived = totalArchived,
                    RecentMessages = recentMessages
                };

                ViewBag.MessageStats = messageStats;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading messages overview for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load messages at this time.";
                return View();
            }
        }

        public async Task<IActionResult> Inbox(int page = 1, int pageSize = 20)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var totalMessages = await _db.Messages
                    .CountAsync(m => m.RecipientId == currentUser.Id && !m.RecipientDeleted);

                var messages = await _db.Messages
                    .Where(m => m.RecipientId == currentUser.Id && !m.RecipientDeleted)
                    .Include(m => m.Sender)
                    .Include(m => m.Attachments)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(m => new MessageSummaryViewModel
                    {
                        Id = m.Id,
                        Subject = m.Subject,
                        SenderName = $"{m.Sender.FirstName} {m.Sender.LastName}",
                        SenderEmail = m.Sender.Email,
                        SentDate = m.CreatedAtUtc,
                        IsRead = m.IsRead,
                        Priority = m.Priority,
                        Preview = m.Body.Length > 100 ? m.Body.Substring(0, 100) + "..." : m.Body,
                        HasAttachments = m.Attachments.Any(),
                        ReplyCount = m.Replies.Count
                    })
                    .ToListAsync();

                var model = new MessageListViewModel
                {
                    Messages = messages,
                    TotalCount = totalMessages,
                    Page = page,
                    PageSize = pageSize,
                    Filter = "inbox",
                    UnreadCount = await _db.Messages.CountAsync(m => m.RecipientId == currentUser.Id && !m.IsRead && !m.RecipientDeleted)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inbox for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load inbox at this time.";
                return View(new MessageListViewModel());
            }
        }

        public async Task<IActionResult> Sent(int page = 1, int pageSize = 20)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var totalMessages = await _db.Messages
                    .CountAsync(m => m.SenderId == currentUser.Id && !m.SenderDeleted);

                var messages = await _db.Messages
                    .Where(m => m.SenderId == currentUser.Id && !m.SenderDeleted)
                    .Include(m => m.Recipient)
                    .Include(m => m.Attachments)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(m => new MessageSummaryViewModel
                    {
                        Id = m.Id,
                        Subject = m.Subject,
                        RecipientName = $"{m.Recipient.FirstName} {m.Recipient.LastName}",
                        RecipientEmail = m.Recipient.Email,
                        SentDate = m.CreatedAtUtc,
                        IsRead = m.IsRead,
                        Priority = m.Priority,
                        Preview = m.Body.Length > 100 ? m.Body.Substring(0, 100) + "..." : m.Body,
                        HasAttachments = m.Attachments.Any(),
                        ReplyCount = m.Replies.Count
                    })
                    .ToListAsync();

                var model = new MessageListViewModel
                {
                    Messages = messages,
                    TotalCount = totalMessages,
                    Page = page,
                    PageSize = pageSize,
                    Filter = "sent"
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading sent messages for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load sent messages at this time.";
                return View(new MessageListViewModel());
            }
        }

        public async Task<IActionResult> Compose(Guid? replyToId, string? to)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Get available recipients (faculty and admin users)
                var recipients = await _userManager.GetUsersInRoleAsync("Faculty");
                var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                var allRecipients = recipients.Concat(adminUsers).ToList();

                var model = new ComposeMessageViewModel
                {
                    AvailableRecipients = allRecipients,
                    ParentMessageId = replyToId
                };

                // If replying to a message, populate with reply data
                if (replyToId.HasValue)
                {
                    var parentMessage = await _db.Messages
                        .Include(m => m.Sender)
                        .FirstOrDefaultAsync(m => m.Id == replyToId.Value);

                    if (parentMessage != null)
                    {
                        model.RecipientId = parentMessage.SenderId;
                        model.RecipientName = $"{parentMessage.Sender.FirstName} {parentMessage.Sender.LastName}";
                        model.Subject = parentMessage.Subject.StartsWith("Re:") ? parentMessage.Subject : $"Re: {parentMessage.Subject}";
                    }
                }
                else if (!string.IsNullOrEmpty(to))
                {
                    var recipient = allRecipients.FirstOrDefault(r => r.Email == to);
                    if (recipient != null)
                    {
                        model.RecipientId = recipient.Id;
                        model.RecipientName = $"{recipient.FirstName} {recipient.LastName}";
                    }
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading compose form for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load compose form at this time.";
                return View(new ComposeMessageViewModel());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(ComposeMessageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // Reload recipients for form
                var recipients = await _userManager.GetUsersInRoleAsync("Faculty");
                var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                model.AvailableRecipients = recipients.Concat(adminUsers).ToList();
                return View("Compose", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Verify recipient exists
                var recipient = await _userManager.FindByIdAsync(model.RecipientId);
                if (recipient == null)
                {
                    ModelState.AddModelError("RecipientId", "Invalid recipient selected.");
                    var recipients = await _userManager.GetUsersInRoleAsync("Faculty");
                    var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                    model.AvailableRecipients = recipients.Concat(adminUsers).ToList();
                    return View("Compose", model);
                }

                // Create message
                var message = new Message
                {
                    Id = Guid.NewGuid(),
                    SenderId = currentUser.Id,
                    RecipientId = model.RecipientId,
                    Subject = model.Subject,
                    Body = model.Body,
                    Priority = model.Priority,
                    Status = MessageStatus.Sent,
                    ParentMessageId = model.ParentMessageId,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow
                };

                _db.Messages.Add(message);

                // Handle attachments if any
                if (model.Attachments != null && model.Attachments.Count > 0)
                {
                    var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "messages");
                    Directory.CreateDirectory(uploadsPath);

                    foreach (var file in model.Attachments)
                    {
                        if (file.Length > 0)
                        {
                            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                            var filePath = Path.Combine(uploadsPath, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            var attachment = new MessageAttachment
                            {
                                Id = Guid.NewGuid(),
                                MessageId = message.Id,
                                FileName = file.FileName,
                                FilePath = $"/uploads/messages/{fileName}",
                                ContentType = file.ContentType,
                                FileSize = file.Length,
                                CreatedAtUtc = DateTime.UtcNow,
                                UpdatedAtUtc = DateTime.UtcNow
                            };

                            _db.MessageAttachments.Add(attachment);
                        }
                    }
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation("Message sent from {UserId} to {RecipientId}: {Subject}", currentUser.Id, model.RecipientId, model.Subject);

                TempData["SuccessMessage"] = "Message sent successfully!";
                return Redirect("/Student/Messages/Sent");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message for user {UserId}", User.Identity?.Name);
                TempData["ErrorMessage"] = "Failed to send message. Please try again.";
                return Redirect("/Student/Messages/Compose");
            }
        }

        public async Task<IActionResult> Details(Guid messageId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock message details
                var mockMessage = new
                {
                    Id = messageId,
                    From = "Prof. John Smith",
                    FromEmail = "j.smith@itmcollege.edu",
                    To = $"{currentUser.FirstName} {currentUser.LastName}",
                    ToEmail = currentUser.Email,
                    Subject = "Assignment Feedback - Data Structures",
                    Date = DateTime.Now.AddHours(-2),
                    IsRead = true,
                    IsImportant = true,
                    Content = @"Dear Student,

I have reviewed your assignment on Binary Trees and I'm pleased to inform you that your work demonstrates excellent understanding of the concepts.

Your implementation of the tree traversal algorithms is particularly well done. The code is clean, well-commented, and efficiently handles edge cases.

Areas of strength:
- Clear code structure and documentation
- Proper handling of null references
- Efficient time complexity

Minor suggestions for improvement:
- Consider adding more comprehensive test cases
- Some variable names could be more descriptive

Overall Grade: A-
Keep up the excellent work!

Best regards,
Prof. John Smith
Computer Science Department",
                    Attachments = new[]
                    {
                        new { FileName = "Assignment_Feedback.pdf", Size = "245 KB" },
                        new { FileName = "Code_Review.docx", Size = "128 KB" }
                    }
                };

                ViewBag.Message = mockMessage;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading message details for message {MessageId}", messageId);
                ViewBag.ErrorMessage = "Unable to load message details at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Reply(int messageId, string replyMessage)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(replyMessage))
                {
                    TempData["ErrorMessage"] = "Reply message cannot be empty.";
                    return RedirectToAction(nameof(Details), new { messageId });
                }

                // Mock reply logic
                _logger.LogInformation("Reply sent by {UserId} to message {MessageId}", currentUser.Id, messageId);

                TempData["SuccessMessage"] = "Reply sent successfully!";
                return RedirectToAction(nameof(Details), new { messageId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending reply for message {MessageId}", messageId);
                TempData["ErrorMessage"] = "Failed to send reply. Please try again.";
                return RedirectToAction(nameof(Details), new { messageId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int messageId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock delete logic
                _logger.LogInformation("Message {MessageId} deleted by {UserId}", messageId, currentUser.Id);

                TempData["SuccessMessage"] = "Message deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                TempData["ErrorMessage"] = "Failed to delete message. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int messageId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Json(new { success = false, message = "User not authenticated" });

                // Mock mark as read logic
                _logger.LogInformation("Message {MessageId} marked as read by {UserId}", messageId, currentUser.Id);

                return Json(new { success = true, message = "Message marked as read" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message {MessageId} as read", messageId);
                return Json(new { success = false, message = "Failed to mark message as read" });
            }
        }

        public async Task<IActionResult> Archive()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock archived messages
                var mockArchivedMessages = new[]
                {
                    new { Id = 1, From = "Prof. Michael Brown", Subject = "Previous Semester Results", Date = DateTime.Now.AddDays(-30), Category = "Academic" },
                    new { Id = 2, From = "Events Committee", Subject = "Cultural Fest 2023 Results", Date = DateTime.Now.AddDays(-45), Category = "Events" },
                    new { Id = 3, From = "Placement Cell", Subject = "Campus Interview Schedule", Date = DateTime.Now.AddDays(-60), Category = "Placement" },
                    new { Id = 4, From = "Library Services", Subject = "Book Purchase Recommendations", Date = DateTime.Now.AddDays(-75), Category = "Library" }
                };

                ViewBag.ArchivedMessages = mockArchivedMessages;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading archived messages for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load archived messages at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> ArchiveMessage(int messageId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock archive logic
                _logger.LogInformation("Message {MessageId} archived by {UserId}", messageId, currentUser.Id);

                TempData["SuccessMessage"] = "Message archived successfully!";
                return RedirectToAction(nameof(Archive));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving message {MessageId}", messageId);
                TempData["ErrorMessage"] = "Failed to archive message. Please try again.";
                return RedirectToAction(nameof(Index));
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
                    // Get real search results from database
                    var messages = await _db.Messages
                        .Where(m => (m.SenderId == currentUser.Id || m.RecipientId == currentUser.Id) &&
                                   (m.Subject.Contains(query) || m.Content.Contains(query)))
                        .Include(m => m.Sender)
                        .Include(m => m.Recipient)
                        .OrderByDescending(m => m.CreatedAtUtc)
                        .Take(10)
                        .Select(m => new {
                            Id = m.Id,
                            From = m.SenderId == currentUser.Id ? "You" : m.Sender!.FirstName + " " + m.Sender.LastName,
                            Subject = m.Subject,
                            Date = m.CreatedAtUtc,
                            Snippet = m.Content.Length > 100 ? m.Content.Substring(0, 100) + "..." : m.Content
                        })
                        .ToListAsync();

                    searchResults = messages.Cast<object>().ToList();
                }

                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = searchResults;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching messages for user {UserId} with query {Query}", User.Identity?.Name, query);
                ViewBag.ErrorMessage = "Unable to perform search at this time.";
                return View();
            }
        }
    }
}