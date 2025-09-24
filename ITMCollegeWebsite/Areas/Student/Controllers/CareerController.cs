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
    public class CareerController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<CareerController> _logger;

        public CareerController(AppDbContext db, UserManager<User> userManager, ILogger<CareerController> logger)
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

                var totalJobs = await _db.CareerOpportunities
                    .Where(co => co.IsActive && co.ApplicationDeadline > DateTime.UtcNow)
                    .CountAsync();

                var totalInternships = await _db.CareerOpportunities
                    .Where(co => co.IsActive && co.Type == JobType.Internship && co.ApplicationDeadline > DateTime.UtcNow)
                    .CountAsync();

                var totalCompanies = await _db.CareerOpportunities
                    .Where(co => co.IsActive)
                    .Select(co => co.Company)
                    .Distinct()
                    .CountAsync();

                var myApplications = await _db.JobApplications
                    .Where(ja => ja.StudentId == currentUser.StudentId)
                    .CountAsync();

                var upcomingEvents = await _db.Events
                    .Where(e => e.IsActive && e.EventDate >= DateTime.UtcNow &&
                               (e.Title.ToLower().Contains("career") || e.Title.ToLower().Contains("job") ||
                                e.Title.ToLower().Contains("placement") || e.Title.ToLower().Contains("interview")))
                    .OrderBy(e => e.EventDate)
                    .Take(5)
                    .Select(e => new {
                        Title = e.Title,
                        Company = "ITM College",
                        Date = e.EventDate,
                        Type = GetEventType(e.Title)
                    })
                    .ToListAsync();

                var careerData = new
                {
                    Services = new[]
                    {
                        new { Title = "Job Opportunities", Description = "Browse current job openings and internship positions", Icon = "fas fa-briefcase", Count = totalJobs, Url = "Jobs" },
                        new { Title = "My Applications", Description = "Track your job application status", Icon = "fas fa-file-alt", Count = myApplications, Url = "Applications" },
                        new { Title = "Interview Preparation", Description = "Tips, guides, and mock interview sessions", Icon = "fas fa-comments", Count = 0, Url = "Interview" },
                        new { Title = "Career Events", Description = "Upcoming career fairs and workshops", Icon = "fas fa-calendar", Count = upcomingEvents.Count, Url = "Events" },
                        new { Title = "Company Profiles", Description = "Learn about potential employers", Icon = "fas fa-building", Count = totalCompanies, Url = "Companies" },
                        new { Title = "Resume Builder", Description = "Create and download professional resumes", Icon = "fas fa-file-user", Count = 0, Url = "Resume" }
                    },
                    UpcomingEvents = upcomingEvents,
                    QuickStats = new
                    {
                        TotalJobs = totalJobs,
                        TotalInternships = totalInternships,
                        TotalCompanies = totalCompanies,
                        MyApplications = myApplications
                    }
                };

                ViewBag.CareerData = careerData;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading career services for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load career services at this time.";
                ViewBag.CareerData = new { Services = new List<object>(), UpcomingEvents = new List<object>(), QuickStats = new { TotalJobs = 0, TotalInternships = 0, TotalCompanies = 0, MyApplications = 0 } };
                return View();
            }
        }

        public async Task<IActionResult> Jobs()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var jobs = await _db.CareerOpportunities
                    .Where(co => co.IsActive && co.ApplicationDeadline > DateTime.UtcNow)
                    .Include(co => co.Applications.Where(ja => ja.StudentId == currentUser.StudentId))
                    .OrderByDescending(co => co.CreatedAtUtc)
                    .Select(co => new {
                        Id = co.Id,
                        Title = co.Title,
                        Company = co.Company,
                        Location = co.Location,
                        Type = co.Type.ToString(),
                        Experience = co.Experience.ToString(),
                        SalaryRange = co.SalaryMin.HasValue && co.SalaryMax.HasValue ?
                                    $"${co.SalaryMin:N0} - ${co.SalaryMax:N0}" : "Salary not specified",
                        ApplicationDeadline = co.ApplicationDeadline,
                        CompanyLogo = co.CompanyLogo,
                        HasApplied = co.Applications.Any(),
                        DaysUntilDeadline = (co.ApplicationDeadline - DateTime.UtcNow).Days
                    })
                    .ToListAsync();

                ViewBag.Jobs = jobs;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading jobs for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load job opportunities at this time.";
                ViewBag.Jobs = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> JobDetails(Guid jobId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var job = await _db.CareerOpportunities
                    .Include(co => co.Applications.Where(ja => ja.StudentId == currentUser.StudentId))
                    .FirstOrDefaultAsync(co => co.Id == jobId && co.IsActive);

                if (job == null)
                {
                    ViewBag.ErrorMessage = "Job opportunity not found.";
                    return View();
                }

                var jobDetails = new
                {
                    Id = job.Id,
                    Title = job.Title,
                    Company = job.Company,
                    Description = job.Description,
                    Requirements = job.Requirements,
                    Location = job.Location,
                    Type = job.Type.ToString(),
                    Experience = job.Experience.ToString(),
                    SalaryRange = job.SalaryMin.HasValue && job.SalaryMax.HasValue ?
                                $"${job.SalaryMin:N0} - ${job.SalaryMax:N0}" : "Salary not specified",
                    ApplicationDeadline = job.ApplicationDeadline,
                    CompanyLogo = job.CompanyLogo,
                    ContactEmail = job.ContactEmail,
                    Skills = job.Skills?.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToArray() ?? new string[0],
                    HasApplied = job.Applications.Any(),
                    ApplicationStatus = job.Applications.FirstOrDefault()?.Status.ToString()
                };

                ViewBag.JobDetails = jobDetails;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading job details for job {JobId}", jobId);
                ViewBag.ErrorMessage = "Unable to load job details at this time.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Apply(Guid jobId, string coverLetter = "")
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                    return Json(new { success = false, message = "User not authenticated" });

                var job = await _db.CareerOpportunities
                    .FirstOrDefaultAsync(co => co.Id == jobId && co.IsActive && co.ApplicationDeadline > DateTime.UtcNow);

                if (job == null)
                    return Json(new { success = false, message = "Job opportunity not found or deadline passed" });

                var existingApplication = await _db.JobApplications
                    .FirstOrDefaultAsync(ja => ja.OpportunityId == jobId && ja.StudentId == currentUser.StudentId);

                if (existingApplication != null)
                    return Json(new { success = false, message = "You have already applied for this position" });

                var application = new JobApplication
                {
                    OpportunityId = jobId,
                    StudentId = currentUser.StudentId,
                    CoverLetter = coverLetter,
                    Status = ApplicationStatus.Applied,
                    AppliedAt = DateTime.UtcNow
                };

                _db.JobApplications.Add(application);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Student {StudentId} applied for job {JobId}", currentUser.StudentId, jobId);

                return Json(new { success = true, message = "Application submitted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying for job {JobId}", jobId);
                return Json(new { success = false, message = "Failed to submit application" });
            }
        }

        public async Task<IActionResult> Applications()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null) return Challenge();

                var applications = await _db.JobApplications
                    .Where(ja => ja.StudentId == currentUser.StudentId)
                    .Include(ja => ja.Opportunity)
                    .OrderByDescending(ja => ja.AppliedAt)
                    .Select(ja => new {
                        Id = ja.Id,
                        JobTitle = ja.Opportunity != null ? ja.Opportunity.Title : "Unknown",
                        Company = ja.Opportunity != null ? ja.Opportunity.Company : "Unknown",
                        AppliedAt = ja.AppliedAt,
                        Status = ja.Status.ToString(),
                        StatusColor = GetStatusColor(ja.Status),
                        Notes = ja.Notes
                    })
                    .ToListAsync();

                ViewBag.Applications = applications;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading applications for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load your applications at this time.";
                ViewBag.Applications = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Companies()
        {
            try
            {
                var companies = await _db.CareerOpportunities
                    .Where(co => co.IsActive)
                    .GroupBy(co => co.Company)
                    .Select(g => new {
                        Name = g.Key,
                        OpenPositions = g.Count(co => co.ApplicationDeadline > DateTime.UtcNow),
                        TotalPositions = g.Count(),
                        Logo = g.FirstOrDefault().CompanyLogo,
                        Industries = "Technology"
                    })
                    .OrderByDescending(c => c.OpenPositions)
                    .ToListAsync();

                ViewBag.Companies = companies;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading companies for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load companies at this time.";
                ViewBag.Companies = new List<object>();
                return View();
            }
        }

        public async Task<IActionResult> Events()
        {
            try
            {
                var careerEvents = await _db.Events
                    .Where(e => e.IsActive &&
                               (e.Title.ToLower().Contains("career") || e.Title.ToLower().Contains("job") ||
                                e.Title.ToLower().Contains("placement") || e.Title.ToLower().Contains("interview") ||
                                e.Title.ToLower().Contains("workshop")))
                    .OrderBy(e => e.EventDate)
                    .Select(e => new {
                        Id = e.Id,
                        Title = e.Title,
                        Description = e.Description,
                        Date = e.EventDate,
                        Location = e.Location,
                        Type = GetEventType(e.Title),
                        IsPast = e.EventDate < DateTime.UtcNow
                    })
                    .ToListAsync();

                ViewBag.Events = careerEvents;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading career events for user {UserId}", User.Identity?.Name);
                ViewBag.ErrorMessage = "Unable to load career events at this time.";
                ViewBag.Events = new List<object>();
                return View();
            }
        }

        public IActionResult Resume()
        {
            ViewBag.Message = "Resume builder feature coming soon!";
            return View();
        }

        public IActionResult Interview()
        {
            var interviewTips = new[]
            {
                new { Title = "Research the Company", Description = "Learn about the company's history, values, and recent news" },
                new { Title = "Prepare Your STAR Stories", Description = "Use Situation, Task, Action, Result format for behavioral questions" },
                new { Title = "Practice Common Questions", Description = "Rehearse answers to frequently asked interview questions" },
                new { Title = "Prepare Questions to Ask", Description = "Show interest by asking thoughtful questions about the role" },
                new { Title = "Dress Appropriately", Description = "Choose professional attire suitable for the company culture" }
            };

            ViewBag.InterviewTips = interviewTips;
            return View();
        }

        private string GetEventType(string title)
        {
            var lowerTitle = title.ToLower();
            if (lowerTitle.Contains("placement")) return "Placement";
            if (lowerTitle.Contains("workshop")) return "Workshop";
            if (lowerTitle.Contains("interview")) return "Interview";
            if (lowerTitle.Contains("fair")) return "Career Fair";
            return "Event";
        }

        private string GetStatusColor(ApplicationStatus status)
        {
            return status switch
            {
                ApplicationStatus.Applied => "#17a2b8",
                ApplicationStatus.UnderReview => "#ffc107",
                ApplicationStatus.Shortlisted => "#fd7e14",
                ApplicationStatus.Interviewed => "#6f42c1",
                ApplicationStatus.Offered => "#28a745",
                ApplicationStatus.Rejected => "#dc3545",
                ApplicationStatus.Withdrawn => "#6c757d",
                _ => "#6c757d"
            };
        }
    }
}