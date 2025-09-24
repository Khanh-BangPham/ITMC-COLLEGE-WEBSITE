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
    public class HandbookController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<HandbookController> _logger;

        public HandbookController(AppDbContext db, UserManager<User> userManager, ILogger<HandbookController> logger)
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

                var sections = Enum.GetValues<HandbookSection>()
                    .Select(section => new {
                        Id = (int)section,
                        Title = GetSectionTitle(section),
                        Description = GetSectionDescription(section),
                        Icon = GetSectionIcon(section),
                        ItemCount = _db.HandbookContents.Count(c => c.Section == section && c.IsActive)
                    })
                    .ToArray();

                var quickLinks = new[]
                {
                    new { Title = "Academic Calendar", Url = "/Student/Calendar", Icon = "fas fa-calendar" },
                    new { Title = "Course Registration", Url = "/Student/Registration", Icon = "fas fa-book-open" },
                    new { Title = "Emergency Contacts", Url = "/Student/Handbook/EmergencyContacts", Icon = "fas fa-phone" },
                    new { Title = "FAQ", Url = "/Student/Handbook/FAQ", Icon = "fas fa-question-circle" }
                };

                var recentUpdates = await _db.HandbookContents
                    .Where(c => c.IsActive)
                    .OrderByDescending(c => c.LastReviewedAt)
                    .Take(5)
                    .Select(c => new {
                        Title = c.Title,
                        Date = c.LastReviewedAt,
                        Section = GetSectionTitle(c.Section)
                    })
                    .ToListAsync();

                var handbookData = new
                {
                    Sections = sections,
                    QuickLinks = quickLinks,
                    RecentUpdates = recentUpdates
                };

                ViewBag.HandbookData = handbookData;
                ViewData["Title"] = "Student Handbook";
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading student handbook for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load student handbook at this time.";
                ViewBag.HandbookData = new { Sections = new object[0], QuickLinks = new object[0], RecentUpdates = new object[0] };
                return View();
            }
        }

        public async Task<IActionResult> Section(int sectionId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                if (!Enum.IsDefined(typeof(HandbookSection), sectionId))
                {
                    ViewBag.ErrorMessage = "Invalid section.";
                    return View();
                }

                var section = (HandbookSection)sectionId;
                var content = await _db.HandbookContents
                    .Where(c => c.Section == section && c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Title)
                    .Select(c => new {
                        Title = c.Title,
                        Content = c.Content,
                        LastUpdated = c.LastReviewedAt,
                        Type = c.Type.ToString()
                    })
                    .ToListAsync();

                var sectionData = new
                {
                    Id = sectionId,
                    Title = GetSectionTitle(section),
                    Description = GetSectionDescription(section),
                    Content = content
                };

                ViewBag.SectionData = sectionData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading handbook section {SectionId}", sectionId);
                ViewBag.ErrorMessage = "Unable to load handbook section at this time.";
                ViewBag.SectionData = new { Id = sectionId, Title = "", Description = "", Content = new object[0] };
                return View();
            }
        }

        public async Task<IActionResult> Search(string query)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var searchResults = new object[0];

                if (!string.IsNullOrWhiteSpace(query))
                {
                    searchResults = await _db.HandbookContents
                        .Where(c => c.IsActive &&
                               (c.Title.Contains(query) ||
                                c.Content.Contains(query) ||
                                c.Keywords.Contains(query)))
                        .Select(c => new {
                            Title = c.Title,
                            Section = GetSectionTitle(c.Section),
                            Content = c.Content.Length > 200 ? c.Content.Substring(0, 200) + "..." : c.Content,
                            SectionId = (int)c.Section
                        })
                        .Take(20)
                        .ToArrayAsync();
                }

                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = searchResults;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching handbook with query {Query}", query);
                ViewBag.ErrorMessage = "Unable to perform search at this time.";
                ViewBag.SearchQuery = query;
                ViewBag.SearchResults = new object[0];
                return View();
            }
        }

        public async Task<IActionResult> Download()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                // Mock handbook PDF download
                _logger.LogInformation("Student handbook downloaded by user {UserId}", currentUser.Id);

                var content = System.Text.Encoding.UTF8.GetBytes("Mock Student Handbook PDF Content");
                return File(content, "application/pdf", "ITM-College-Student-Handbook.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading student handbook");
                TempData["ErrorMessage"] = "Unable to download handbook at this time.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> FAQ()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var faqs = await _db.FAQs
                    .Where(f => f.IsActive)
                    .OrderBy(f => f.Category)
                    .ThenBy(f => f.DisplayOrder)
                    .Select(f => new {
                        Id = f.Id,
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
                ViewBag.ErrorMessage = "Unable to load FAQ at this time.";
                ViewBag.FAQs = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> EmergencyContacts()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var allContacts = await _db.EmergencyContacts
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Category)
                    .ThenBy(c => c.DisplayOrder)
                    .Select(c => new {
                        Title = c.Title,
                        Phone = c.Phone,
                        Email = c.Email,
                        Available = c.Available,
                        Category = c.Category,
                        Description = c.Description,
                        IsEmergency = c.IsEmergency
                    })
                    .ToListAsync();

                var contacts = new
                {
                    Emergency = allContacts.Where(c => c.Category == "Emergency" || c.IsEmergency).ToArray(),
                    Administrative = allContacts.Where(c => c.Category == "Administrative").ToArray(),
                    Support = allContacts.Where(c => c.Category == "Support").ToArray()
                };

                ViewBag.Contacts = contacts;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading emergency contacts for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load emergency contacts at this time.";
                ViewBag.Contacts = new { Emergency = new object[0], Administrative = new object[0], Support = new object[0] };
                return View();
            }
        }
        private string GetSectionTitle(HandbookSection section)
        {
            return section switch
            {
                HandbookSection.AcademicPolicies => "Academic Policies",
                HandbookSection.StudentConduct => "Student Conduct",
                HandbookSection.CampusLife => "Campus Life",
                HandbookSection.ITServices => "IT Services",
                HandbookSection.LibraryServices => "Library Services",
                HandbookSection.FinancialInformation => "Financial Information",
                _ => "Unknown Section"
            };
        }

        private string GetSectionDescription(HandbookSection section)
        {
            return section switch
            {
                HandbookSection.AcademicPolicies => "Course registration, grading, attendance policies",
                HandbookSection.StudentConduct => "Code of conduct, disciplinary procedures, ethics",
                HandbookSection.CampusLife => "Facilities, services, clubs and organizations",
                HandbookSection.ITServices => "Email, WiFi, computer labs, software access",
                HandbookSection.LibraryServices => "Library hours, resources, borrowing policies",
                HandbookSection.FinancialInformation => "Fees, scholarships, payment procedures",
                _ => "Section description"
            };
        }

        private string GetSectionIcon(HandbookSection section)
        {
            return section switch
            {
                HandbookSection.AcademicPolicies => "fas fa-graduation-cap",
                HandbookSection.StudentConduct => "fas fa-users",
                HandbookSection.CampusLife => "fas fa-university",
                HandbookSection.ITServices => "fas fa-laptop",
                HandbookSection.LibraryServices => "fas fa-book",
                HandbookSection.FinancialInformation => "fas fa-dollar-sign",
                _ => "fas fa-info-circle"
            };
        }
    }
}