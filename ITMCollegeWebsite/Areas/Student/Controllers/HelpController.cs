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
    public class HelpController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<HelpController> _logger;

        public HelpController(AppDbContext db, UserManager<User> userManager, ILogger<HelpController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var helpData = new
            {
                Categories = new[]
                {
                    new { Title = "Getting Started", Description = "Learn the basics of using the student portal", Icon = "fas fa-play-circle", Url = "GettingStarted", Articles = 8 },
                    new { Title = "Account Issues", Description = "Password reset, profile updates, and login problems", Icon = "fas fa-user-circle", Url = "AccountIssues", Articles = 12 },
                    new { Title = "Course Registration", Description = "How to register for courses and manage your schedule", Icon = "fas fa-calendar-plus", Url = "RegistrationHelp", Articles = 15 },
                    new { Title = "Technical Issues", Description = "Troubleshoot common technical problems", Icon = "fas fa-tools", Url = "TechnicalIssues", Articles = 10 },
                    new { Title = "Payment Help", Description = "Fee payment, refunds, and billing questions", Icon = "fas fa-credit-card", Url = "PaymentHelp", Articles = 7 },
                    new { Title = "Course Materials", Description = "Accessing and downloading course content", Icon = "fas fa-book", Url = "CourseHelp", Articles = 9 }
                },
                QuickLinks = new[]
                {
                    new { Title = "Video Tutorials", Icon = "fas fa-video", Url = "VideoTutorials" },
                    new { Title = "FAQ", Icon = "fas fa-question-circle", Url = "FAQ" },
                    new { Title = "Contact Support", Icon = "fas fa-headset", Url = "ContactSupport" },
                    new { Title = "System Requirements", Icon = "fas fa-desktop", Url = "SystemRequirements" }
                },
                PopularArticles = new[]
                {
                    new { Title = "How to reset your password", Views = 1250, Category = "Account" },
                    new { Title = "Course registration guide", Views = 980, Category = "Registration" },
                    new { Title = "Accessing course materials", Views = 875, Category = "Courses" }
                }
            };

            ViewBag.HelpData = helpData;
            return View();
        }

        public IActionResult GettingStarted()
        {
            var guides = new[]
            {
                new { Title = "First Login", Content = "Learn how to log into your student portal for the first time", Steps = 5 },
                new { Title = "Dashboard Overview", Content = "Understanding your student dashboard and its features", Steps = 8 },
                new { Title = "Profile Setup", Content = "Complete your student profile and update personal information", Steps = 6 },
                new { Title = "Navigation Guide", Content = "Learn how to navigate through different sections of the portal", Steps = 7 }
            };

            ViewBag.Guides = guides;
            return View();
        }

        public IActionResult UserGuide()
        {
            var userGuide = new
            {
                Sections = new[]
                {
                    new { Title = "Dashboard", Description = "Overview of your academic progress and quick actions", Topics = new[] { "Overview widgets", "Quick actions", "Recent activity", "Notifications" } },
                    new { Title = "Courses", Description = "Managing your enrolled courses and assignments", Topics = new[] { "Course list", "Assignments", "Materials", "Grades" } },
                    new { Title = "Registration", Description = "Course registration and schedule management", Topics = new[] { "Available courses", "Prerequisites", "Schedule conflicts", "Add/Drop" } },
                    new { Title = "Profile", Description = "Managing your personal information and settings", Topics = new[] { "Personal details", "Password change", "Preferences", "Privacy settings" } }
                }
            };

            ViewBag.UserGuide = userGuide;
            return View();
        }

        public IActionResult VideoTutorials()
        {
            var videos = new[]
            {
                new { Title = "Student Portal Overview", Duration = "5:30", Category = "Getting Started", Thumbnail = "/images/tutorials/overview.jpg", Views = 2341 },
                new { Title = "Course Registration Process", Duration = "8:15", Category = "Registration", Thumbnail = "/images/tutorials/registration.jpg", Views = 1876 },
                new { Title = "Accessing Course Materials", Duration = "6:45", Category = "Courses", Thumbnail = "/images/tutorials/materials.jpg", Views = 1654 },
                new { Title = "Using the Grade Portal", Duration = "4:20", Category = "Grades", Thumbnail = "/images/tutorials/grades.jpg", Views = 1432 },
                new { Title = "Payment and Billing", Duration = "7:10", Category = "Financial", Thumbnail = "/images/tutorials/payments.jpg", Views = 1198 }
            };

            ViewBag.Videos = videos;
            return View();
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
                        Category = f.Category,
                        Helpful = f.ViewCount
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
                    new { Question = "How do I reset my password?", Answer = "Go to the login page and click 'Forgot Password'. Enter your email address and follow the instructions sent to your email.", Category = "Account", Helpful = 0 },
                    new { Question = "How can I register for courses?", Answer = "Navigate to the Registration section in your student portal. Select courses from the available list and add them to your cart. Review and confirm your registration.", Category = "Registration", Helpful = 0 },
                    new { Question = "Where can I find my grades?", Answer = "Your grades are available in the Grades section of your dashboard. You can view current grades and download transcripts.", Category = "Academic", Helpful = 0 }
                };
                
                ViewBag.FAQs = fallbackFaqs;
                return View();
            }
        }

        public IActionResult SearchHelp(string query)
        {
            var searchResults = new object[0];

            if (!string.IsNullOrWhiteSpace(query))
            {
                searchResults = new[]
                {
                    new { Title = "Password Reset Guide", Content = "Step-by-step instructions for resetting your password", Category = "Account", Type = "Article" },
                    new { Title = "Course Registration Tutorial", Content = "Complete guide to registering for courses", Category = "Registration", Type = "Video" },
                    new { Title = "Accessing Materials FAQ", Content = "Frequently asked questions about course materials", Category = "Materials", Type = "FAQ" }
                };
            }

            ViewBag.SearchQuery = query;
            ViewBag.SearchResults = searchResults;
            return View();
        }

        public IActionResult ContactSupport()
        {
            var contactOptions = new
            {
                SupportChannels = new dynamic[]
                {
                    new { Type = "Live Chat", Description = "Get instant help from our support team", Available = true, WaitTime = "2-3 minutes", Icon = "fas fa-comments" },
                    new { Type = "Support Ticket", Description = "Submit a detailed support request", Available = true, ResponseTime = "4-6 hours", Icon = "fas fa-ticket-alt" },
                    new { Type = "Phone Support", Description = "Call our helpdesk for immediate assistance", Available = true, Hours = "9 AM - 6 PM", Icon = "fas fa-phone" },
                    new { Type = "Email Support", Description = "Send us an email with your questions", Available = true, ResponseTime = "24 hours", Icon = "fas fa-envelope" }
                },
                ContactInfo = new
                {
                    Email = "support@itmcollege.edu",
                    Phone = "+91-11-2345-6700",
                    Hours = "Monday - Friday: 9:00 AM - 6:00 PM"
                }
            };

            ViewBag.ContactOptions = contactOptions;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SubmitHelpRequest(string subject, string message, string category)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message))
                {
                    TempData["ErrorMessage"] = "Please provide both subject and message.";
                    return RedirectToAction(nameof(ContactSupport));
                }

                _logger.LogInformation("Help request submitted by user {UserId}: {Subject}", currentUser.Id, subject);

                TempData["SuccessMessage"] = "Help request submitted successfully! We'll get back to you soon.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting help request for user {UserId}", User.Identity?.Name);
                TempData["ErrorMessage"] = "Failed to submit help request. Please try again.";
                return RedirectToAction(nameof(ContactSupport));
            }
        }

        public IActionResult TechnicalIssues() => View();
        public IActionResult AccountIssues() => View();
        public IActionResult CourseHelp() => View();
        public IActionResult PaymentHelp() => View();
        public IActionResult RegistrationHelp() => View();

        public IActionResult SystemRequirements()
        {
            var requirements = new
            {
                MinimumRequirements = new
                {
                    OS = "Windows 10, macOS 10.14, Ubuntu 18.04 or later",
                    Browser = "Chrome 80+, Firefox 75+, Safari 13+, Edge 80+",
                    RAM = "4 GB minimum, 8 GB recommended",
                    Storage = "500 MB available space",
                    Internet = "Broadband connection (5 Mbps minimum)"
                },
                RecommendedRequirements = new
                {
                    OS = "Windows 11, macOS 12+, Ubuntu 20.04+",
                    Browser = "Latest version of Chrome or Firefox",
                    RAM = "8 GB or more",
                    Storage = "2 GB available space",
                    Internet = "High-speed broadband (25 Mbps or higher)"
                },
                SupportedBrowsers = new[]
                {
                    new { Name = "Google Chrome", Version = "80+", Recommended = true },
                    new { Name = "Mozilla Firefox", Version = "75+", Recommended = true },
                    new { Name = "Microsoft Edge", Version = "80+", Recommended = false },
                    new { Name = "Safari", Version = "13+", Recommended = false }
                }
            };

            ViewBag.Requirements = requirements;
            return View();
        }

        public IActionResult BrowserSupport() => View();
        public IActionResult MobileApp() => View();
        public IActionResult Accessibility() => View();
    }
}