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
    public class SupportController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<SupportController> _logger;

        public SupportController(AppDbContext db, UserManager<User> userManager, ILogger<SupportController> logger)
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

                var recentTickets = await _db.SupportTickets
                    .Where(t => t.UserId == currentUser.Id)
                    .OrderByDescending(t => t.CreatedAtUtc)
                    .Take(5)
                    .Select(t => new {
                        Id = t.Id,
                        Subject = t.Subject,
                        Status = t.Status.ToString(),
                        Priority = t.Priority.ToString(),
                        Created = t.CreatedAtUtc
                    })
                    .ToListAsync();

                var supportData = new
                {
                    QuickActions = new[]
                    {
                        new { Title = "Create Support Ticket", Icon = "fas fa-ticket-alt", Url = "CreateTicket", Description = "Submit a new support request" },
                        new { Title = "My Tickets", Icon = "fas fa-list", Url = "MyTickets", Description = "View your support tickets" },
                        new { Title = "Live Chat", Icon = "fas fa-comments", Url = "LiveChat", Description = "Chat with support agent" },
                        new { Title = "FAQ", Icon = "fas fa-question-circle", Url = "FAQ", Description = "Frequently asked questions" }
                    },
                    RecentTickets = recentTickets,
                    ContactInfo = new
                    {
                        Email = "support@itmcollege.edu",
                        Phone = "+91-11-2345-6700",
                        Hours = "Mon-Fri 9AM-6PM"
                    }
                };

                ViewBag.SupportData = supportData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading support dashboard for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load support dashboard at this time.";
                ViewBag.SupportData = new { RecentTickets = new List<object>() };
                return View();
            }
        }

        public IActionResult CreateTicket()
        {
            var ticketTypes = Enum.GetValues<TicketCategory>()
                .Select(c => new { Value = c.ToString(), Text = c.ToString() })
                .ToArray();

            var priorities = Enum.GetValues<TicketPriority>()
                .Select(p => new { Value = p.ToString(), Text = p.ToString() })
                .ToArray();

            ViewBag.TicketTypes = ticketTypes;
            ViewBag.Priorities = priorities;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SubmitTicket(string subject, string description, string category, string priority)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(description))
                {
                    TempData["ErrorMessage"] = "Please provide both subject and description.";
                    return RedirectToAction(nameof(CreateTicket));
                }

                if (!Enum.TryParse<TicketCategory>(category, out var categoryEnum))
                    categoryEnum = TicketCategory.Other;

                if (!Enum.TryParse<TicketPriority>(priority, out var priorityEnum))
                    priorityEnum = TicketPriority.Medium;

                var ticket = new SupportTicket
                {
                    Subject = subject,
                    Description = description,
                    Category = categoryEnum,
                    Priority = priorityEnum,
                    Status = TicketStatus.Open,
                    UserId = currentUser.Id
                };

                _db.SupportTickets.Add(ticket);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Support ticket created by user {UserId}: {Subject}", currentUser.Id, subject);

                TempData["SuccessMessage"] = "Support ticket created successfully! You will receive an email confirmation shortly.";
                return RedirectToAction(nameof(MyTickets));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating support ticket for user {UserId}", User.Identity?.Name);
                TempData["ErrorMessage"] = "Failed to create support ticket. Please try again.";
                return RedirectToAction(nameof(CreateTicket));
            }
        }

        public async Task<IActionResult> MyTickets()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var tickets = await _db.SupportTickets
                    .Where(t => t.UserId == currentUser.Id)
                    .OrderByDescending(t => t.CreatedAtUtc)
                    .Select(t => new {
                        Id = t.Id,
                        Subject = t.Subject,
                        Category = t.Category.ToString(),
                        Priority = t.Priority.ToString(),
                        Status = t.Status.ToString(),
                        Created = t.CreatedAtUtc,
                        LastUpdated = t.UpdatedAtUtc
                    })
                    .ToListAsync();

                ViewBag.Tickets = tickets;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading tickets for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load your tickets at this time.";
                ViewBag.Tickets = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> TicketDetails(Guid ticketId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var ticket = await _db.SupportTickets
                    .Where(t => t.Id == ticketId && t.UserId == currentUser.Id)
                    .Include(t => t.AssignedTo)
                    .Include(t => t.Comments)
                        .ThenInclude(c => c.User)
                    .FirstOrDefaultAsync();

                if (ticket == null)
                {
                    ViewBag.ErrorMessage = "Ticket not found.";
                    return View();
                }

                var ticketDetails = new
                {
                    Id = ticket.Id,
                    Subject = ticket.Subject,
                    Category = ticket.Category.ToString(),
                    Priority = ticket.Priority.ToString(),
                    Status = ticket.Status.ToString(),
                    Created = ticket.CreatedAtUtc,
                    Description = ticket.Description,
                    Comments = ticket.Comments.OrderBy(c => c.CreatedAtUtc).Select(c => new {
                        Author = c.User != null ? (c.User.FirstName + " " + c.User.LastName) : "Unknown",
                        Content = c.Content,
                        Date = c.CreatedAtUtc,
                        IsStaff = c.IsStaffReply
                    }).ToList(),
                    AssignedTo = ticket.AssignedTo != null ? (ticket.AssignedTo.FirstName + " " + ticket.AssignedTo.LastName) : "Unassigned"
                };

                ViewBag.TicketDetails = ticketDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading ticket details for ticket {TicketId}", ticketId);
                ViewBag.ErrorMessage = "Unable to load ticket details at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddComment(Guid ticketId, string comment)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(comment))
                {
                    TempData["ErrorMessage"] = "Comment cannot be empty.";
                    return RedirectToAction(nameof(TicketDetails), new { ticketId });
                }

                var ticket = await _db.SupportTickets
                    .FirstOrDefaultAsync(t => t.Id == ticketId && t.UserId == currentUser.Id);

                if (ticket == null)
                {
                    TempData["ErrorMessage"] = "Ticket not found.";
                    return RedirectToAction(nameof(MyTickets));
                }

                var ticketComment = new SupportTicketComment
                {
                    TicketId = ticketId,
                    UserId = currentUser.Id,
                    Content = comment,
                    IsStaffReply = false
                };

                _db.SupportTicketComments.Add(ticketComment);
                ticket.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                _logger.LogInformation("Comment added to ticket {TicketId} by user {UserId}", ticketId, currentUser.Id);

                TempData["SuccessMessage"] = "Comment added successfully!";
                return RedirectToAction(nameof(TicketDetails), new { ticketId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding comment to ticket {TicketId}", ticketId);
                TempData["ErrorMessage"] = "Failed to add comment. Please try again.";
                return RedirectToAction(nameof(TicketDetails), new { ticketId });
            }
        }

        public async Task<IActionResult> FAQ()
        {
            try
            {
                var faqs = await _db.FAQs
                    .Where(f => f.IsActive)
                    .OrderBy(f => f.Category)
                    .ThenBy(f => f.DisplayOrder)
                    .Select(f => new {
                        Question = f.Question,
                        Answer = f.Answer,
                        Category = f.Category
                    })
                    .ToListAsync();

                ViewBag.FAQs = faqs;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading FAQ for user {UserId}", User.Identity?.Name);
                
                // Fallback to basic FAQ if database fails
                var fallbackFaqs = new[]
                {
                    new { Question = "How do I reset my password?", Answer = "Click on 'Forgot Password' on the login page and follow the instructions sent to your email.", Category = "Account" },
                    new { Question = "How can I register for courses?", Answer = "Go to the Registration section in your student portal during the registration period.", Category = "Academic" },
                    new { Question = "Where can I find my grades?", Answer = "Your grades are available in the Grades section of your student dashboard.", Category = "Academic" },
                    new { Question = "How do I contact technical support?", Answer = "You can create a support ticket, use live chat, or call our helpdesk.", Category = "Technical" }
                };
                
                ViewBag.FAQs = fallbackFaqs;
                return View();
            }
        }

        public IActionResult LiveChat()
        {
            ViewBag.ChatAvailable = true;
            ViewBag.EstimatedWaitTime = "2-3 minutes";
            return View();
        }

        public IActionResult ContactInfo()
        {
            var contactInfo = new
            {
                SupportEmail = "support@itmcollege.edu",
                Phone = "+91-11-2345-6700",
                Hours = "Monday - Friday: 9:00 AM - 6:00 PM",
                Address = "ITM College, Tech Park, New Delhi - 110001",
                Departments = new[]
                {
                    new { Name = "Technical Support", Email = "tech@itmcollege.edu", Phone = "+91-11-2345-6701" },
                    new { Name = "Academic Support", Email = "academic@itmcollege.edu", Phone = "+91-11-2345-6702" },
                    new { Name = "Financial Support", Email = "finance@itmcollege.edu", Phone = "+91-11-2345-6703" }
                }
            };

            ViewBag.ContactInfo = contactInfo;
            return View();
        }

        public IActionResult TechnicalSupport() => View();
        public IActionResult AcademicSupport() => View();
        public IActionResult FinancialSupport() => View();
        public IActionResult ITHelpDesk() => View();
        public IActionResult RemoteSupport() => View();
        public IActionResult Downloads() => View();
        public IActionResult Tutorials() => View();

        [HttpPost]
        public async Task<IActionResult> RequestRemoteSupport(string issue, string preferredTime)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var ticket = new SupportTicket
                {
                    Subject = "Remote Support Request",
                    Description = $"Issue: {issue}\nPreferred Time: {preferredTime}",
                    Category = TicketCategory.Technical,
                    Priority = TicketPriority.Medium,
                    Status = TicketStatus.Open,
                    UserId = currentUser.Id
                };

                _db.SupportTickets.Add(ticket);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Remote support requested by user {UserId} for issue: {Issue}", currentUser.Id, issue);

                TempData["SuccessMessage"] = "Remote support request submitted successfully! A technician will contact you soon.";
                return RedirectToAction(nameof(MyTickets));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error requesting remote support for user {UserId}", User.Identity?.Name);
                TempData["ErrorMessage"] = "Failed to submit remote support request. Please try again.";
                return RedirectToAction(nameof(RemoteSupport));
            }
        }
    }
}