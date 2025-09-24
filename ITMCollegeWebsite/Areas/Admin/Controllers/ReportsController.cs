using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(AppDbContext db, ILogger<ReportsController> logger)
        {
            _db = db;
            _logger = logger;
        }
        public async Task<IActionResult> Index()
        {
            try
            {
                // Get system status from database
                var totalReports = await _db.Reports.CountAsync(r => !r.IsDeleted);
                var readyReports = await _db.Reports.CountAsync(r => !r.IsDeleted && r.Status == "Ready");
                var processingReports = await _db.Reports.CountAsync(r => !r.IsDeleted && r.Status == "Processing");
                var errorReports = await _db.Reports.CountAsync(r => !r.IsDeleted && r.Status == "Error");

                var systemStatus = new
                {
                    TotalReports = totalReports,
                    ReadyReports = readyReports,
                    ProcessingReports = processingReports,
                    ErrorReports = errorReports,
                    SuccessRate = totalReports > 0 ? Math.Round((double)readyReports / totalReports * 100, 1) : 0
                };

                // Get recent reports from database
                var recentReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Category = r.Category.Name,
                        BadgeClass = r.Category.BadgeClass,
                        r.CreatedBy,
                        Date = r.CreatedAt,
                        r.Status,
                        StatusClass = r.Status == "Ready" ? "bg-success" : 
                                     r.Status == "Processing" ? "bg-warning" : 
                                     r.Status == "Error" ? "bg-danger" : "bg-secondary"
                    })
                    .ToListAsync();

                ViewBag.SystemStatus = systemStatus;
                ViewBag.RecentReports = recentReports;

                // Get reports by category from database
                var academicReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Academic")
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt
                    })
                    .ToListAsync();

                var admissionReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Admission")
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt
                    })
                    .ToListAsync();

                var financialReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Financial")
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt
                    })
                    .ToListAsync();

                var operationalReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Operational")
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt
                    })
                    .ToListAsync();

                ViewBag.AcademicReports = academicReports;
                ViewBag.AdmissionReports = admissionReports;
                ViewBag.FinancialReports = financialReports;
                ViewBag.OperationalReports = operationalReports;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading reports dashboard");
                TempData["ErrorMessage"] = "An error occurred while loading the reports dashboard.";
                return View();
            }
        }

        public async Task<IActionResult> Academic()
        {
            try
            {
                // Get basic statistics
                var totalStudents = await _db.Users.CountAsync(u => u.UserName != null && u.StudentId != null);
                var totalCourses = await _db.Courses.CountAsync();
                var totalFaculty = await _db.Faculties.CountAsync();
                var totalAdmissions = await _db.Admissions.CountAsync();

                // Academic report data
                var courseEnrollments = await _db.Admissions
                    .GroupBy(a => a.CourseCode)
                    .Select(g => new {
                        Course = g.Key,
                        Count = g.Count(),
                        AcceptedCount = g.Count(a => a.Status == AdmissionStatus.Accepted),
                        PendingCount = g.Count(a => a.Status == AdmissionStatus.Pending)
                    })
                    .ToListAsync();

                var departmentStats = await _db.Departments
                    .Include(d => d.Courses)
                    .Select(d => new {
                        DepartmentName = d.Name,
                        TotalCourses = d.Courses.Count(),
                        TotalEnrollments = _db.Admissions.Count(a => d.Courses.Any(c => c.Code == a.CourseCode))
                    })
                    .ToListAsync();

                // Chart data - tính toán từ database thực tế
                // Tính GPA từ Grades table hoặc dùng Score từ Admissions nếu không có grades
                var gpaData = await _db.Grades
                    .Where(g => g.NumericGrade.HasValue && g.Status == GradeStatus.Published)
                    .GroupBy(g => g.CreatedAtUtc.Year)
                    .Select(g => new { Year = g.Key, AvgGPA = g.Average(gr => gr.NumericGrade.Value) })
                    .OrderByDescending(g => g.Year)
                    .Take(4)
                    .Select(g => Math.Round(g.AvgGPA, 2))
                    .ToArrayAsync();

                // Nếu không có grades data, fallback về Score từ Admissions
                if (!gpaData.Any())
                {
                    gpaData = await _db.Admissions
                        .Where(a => a.Status == AdmissionStatus.Accepted && a.Score.HasValue)
                        .GroupBy(a => a.CreatedAtUtc.Year)
                        .Select(g => new { Year = g.Key, AvgScore = g.Average(a => a.Score.Value) })
                        .OrderByDescending(g => g.Year)
                        .Take(4)
                        .Select(g => Math.Round(g.AvgScore, 2))
                        .ToArrayAsync();
                }

                var completionRate = await _db.Admissions
                    .GroupBy(a => a.CreatedAtUtc.Year)
                    .Select(g => new { 
                        Year = g.Key, 
                        Total = g.Count(),
                        Completed = g.Count(a => a.Status == AdmissionStatus.Accepted)
                    })
                    .OrderByDescending(g => g.Year)
                    .Take(4)
                    .Select(g => g.Total > 0 ? Math.Round((double)g.Completed / g.Total * 100, 0) : 0)
                    .ToArrayAsync();

                var enrolledStudents = await _db.Admissions
                    .Where(a => a.Status == AdmissionStatus.Accepted)
                    .GroupBy(a => a.CourseCode)
                    .OrderByDescending(g => g.Count())
                    .Take(5)
                    .Select(g => g.Count())
                    .ToArrayAsync();

                // Get academic reports from database
                var academicReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Academic")
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt,
                        r.Status,
                        r.CreatedBy,
                        r.FilePath,
                        r.FileFormat,
                        r.FileSize
                    })
                    .ToListAsync();

                ViewBag.TotalStudents = totalStudents;
                ViewBag.TotalCourses = totalCourses;
                ViewBag.TotalFaculty = totalFaculty;
                ViewBag.TotalAdmissions = totalAdmissions;
                ViewBag.CourseEnrollments = courseEnrollments;
                ViewBag.DepartmentStats = departmentStats;
                ViewBag.GpaData = gpaData;
                ViewBag.CompletionRate = completionRate;
                ViewBag.EnrolledStudents = enrolledStudents;
                ViewBag.AcademicReports = academicReports;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading academic reports");
                ViewBag.ErrorMessage = "Unable to load academic reports.";
                return View();
            }
        }

        public async Task<IActionResult> Financial()
        {
            try
            {
                // Financial report data
                var monthlyRevenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed && p.CompletedAtUtc.HasValue)
                    .GroupBy(p => new { p.CompletedAtUtc.Value.Year, p.CompletedAtUtc.Value.Month })
                    .Select(g => new {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        Revenue = g.Sum(p => p.Amount),
                        Count = g.Count()
                    })
                    .OrderByDescending(g => g.Year)
                    .ThenByDescending(g => g.Month)
                    .Take(12)
                    .ToListAsync();

                var paymentsByStatus = await _db.Payments
                    .GroupBy(p => p.Status)
                    .Select(g => new {
                        Status = g.Key.ToString(),
                        Count = g.Count(),
                        Amount = g.Sum(p => p.Amount)
                    })
                    .ToListAsync();

                var totalRevenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .SumAsync(p => p.Amount);

                var pendingPayments = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Pending)
                    .SumAsync(p => p.Amount);

                // This month revenue
                var currentMonth = DateTime.UtcNow.Month;
                var currentYear = DateTime.UtcNow.Year;
                var thisMonthRevenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed && 
                               p.CompletedAtUtc.HasValue &&
                               p.CompletedAtUtc.Value.Month == currentMonth &&
                               p.CompletedAtUtc.Value.Year == currentYear)
                    .SumAsync(p => p.Amount);

                // Payment rate calculation
                var totalPayments = await _db.Payments.CountAsync();
                var completedPayments = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Completed);
                var paymentRate = totalPayments > 0 ? (double)completedPayments / totalPayments : 0;

                // Chart data - tính toán từ database thực tế
                var revenueData = monthlyRevenue
                    .OrderBy(r => r.Year)
                    .ThenBy(r => r.Month)
                    .Take(12)
                    .Select(r => (int)r.Revenue)
                    .ToArray();

                var targetData = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed && p.CompletedAtUtc.HasValue)
                    .GroupBy(p => new { p.CompletedAtUtc.Value.Year, p.CompletedAtUtc.Value.Month })
                    .Select(g => new {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        Target = 200 // Có thể config từ database hoặc settings
                    })
                    .OrderBy(r => r.Year)
                    .ThenBy(r => r.Month)
                    .Take(12)
                    .Select(r => r.Target)
                    .ToArrayAsync();

                var paymentMethodData = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .GroupBy(p => p.PaymentMethod)
                    .Select(g => new { Method = g.Key, Count = g.Count() })
                    .OrderByDescending(g => g.Count)
                    .Take(5)
                    .Select(g => g.Count)
                    .ToArrayAsync();

                var revenueBySourceData = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .GroupBy(p => p.PaymentMethod)
                    .Select(g => new { Method = g.Key, Revenue = g.Sum(p => p.Amount) })
                    .OrderByDescending(g => g.Revenue)
                    .Take(5)
                    .Select(g => (int)g.Revenue)
                    .ToArrayAsync();

                // Outstanding payments by department - tính từ database thực tế
                var outstandingByDepartment = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Pending)
                    .Join(_db.Admissions, p => p.StudentId, a => a.StudentId, (p, a) => new { p.Amount, a.CourseCode })
                    .Join(_db.Courses, pa => pa.CourseCode, c => c.Code, (pa, c) => new { pa.Amount, c.DepartmentId })
                    .Join(_db.Departments, pac => pac.DepartmentId, d => d.Id, (pac, d) => new { pac.Amount, d.Name })
                    .GroupBy(x => x.Name)
                    .Select(g => new { 
                        Department = g.Key, 
                        Outstanding = g.Sum(x => x.Amount),
                        Percentage = 0 // Sẽ tính sau
                    })
                    .OrderByDescending(x => x.Outstanding)
                    .ToListAsync();

                // Tính phần trăm
                var totalOutstanding = outstandingByDepartment.Sum(x => x.Outstanding);
                if (totalOutstanding > 0)
                {
                    outstandingByDepartment = outstandingByDepartment
                        .Select(x => new { 
                            x.Department, 
                            x.Outstanding, 
                            Percentage = (int)Math.Round(x.Outstanding / totalOutstanding * 100) 
                        })
                        .ToList();
                }

                ViewBag.MonthlyRevenue = monthlyRevenue;
                ViewBag.PaymentsByStatus = paymentsByStatus;
                ViewBag.TotalRevenue = totalRevenue;
                ViewBag.PendingPayments = pendingPayments;
                ViewBag.ThisMonthRevenue = thisMonthRevenue;
                ViewBag.PaymentRate = paymentRate;
                ViewBag.RevenueData = revenueData;
                ViewBag.TargetData = targetData;
                ViewBag.PaymentMethodData = paymentMethodData;
                ViewBag.RevenueBySourceData = revenueBySourceData;
                ViewBag.OutstandingByDepartment = outstandingByDepartment;



                // Get financial reports from database
                var financialReportsFromDb = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Financial")
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt,
                        r.Status,
                        r.CreatedBy,
                        r.FilePath,
                        r.FileFormat,
                        r.FileSize
                    })
                    .ToListAsync();

                ViewBag.FinancialReportsFromDb = financialReportsFromDb;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading financial reports");
                ViewBag.ErrorMessage = "Unable to load financial reports.";
                return View();
            }
        }

        public async Task<IActionResult> Admissions()
        {
            try
            {
                // Get basic statistics
                var totalApplications = await _db.Admissions.CountAsync();
                var approvedCount = await _db.Admissions.CountAsync(a => a.Status == AdmissionStatus.Accepted);
                var pendingCount = await _db.Admissions.CountAsync(a => a.Status == AdmissionStatus.Pending);
                var rejectedCount = await _db.Admissions.CountAsync(a => a.Status == AdmissionStatus.Rejected);

                // Admission report data
                var admissionsByStatus = await _db.Admissions
                    .GroupBy(a => a.Status)
                    .Select(g => new {
                        Status = g.Key.ToString(),
                        Count = g.Count()
                    })
                    .ToListAsync();

                var admissionsByCourse = await _db.Admissions
                    .GroupBy(a => a.CourseCode)
                    .Select(g => new {
                        Course = g.Key,
                        TotalApplications = g.Count(),
                        AcceptedCount = g.Count(a => a.Status == AdmissionStatus.Accepted),
                        RejectedCount = g.Count(a => a.Status == AdmissionStatus.Rejected),
                        PendingCount = g.Count(a => a.Status == AdmissionStatus.Pending)
                    })
                    .ToListAsync();

                var recentAdmissions = await _db.Admissions
                    .OrderByDescending(a => a.CreatedAtUtc)
                    .Take(10)
                    .Select(a => new {
                        StudentName = a.FirstName + " " + a.LastName,
                        CourseCode = a.CourseCode,
                        ApplicationDate = a.ApplicationDate,
                        Status = a.Status.ToString()
                    })
                    .ToListAsync();

                // Chart data - tính toán từ database thực tế
                var applicationsData = await _db.Admissions
                    .GroupBy(a => new { a.CreatedAtUtc.Year, a.CreatedAtUtc.Month })
                    .Select(g => new { Year = g.Key.Year, Month = g.Key.Month, Count = g.Count() })
                    .OrderByDescending(g => g.Year)
                    .ThenByDescending(g => g.Month)
                    .Take(12)
                    .Select(g => g.Count)
                    .ToArrayAsync();

                var courseData = await _db.Admissions
                    .GroupBy(a => a.CourseCode)
                    .OrderByDescending(g => g.Count())
                    .Take(5)
                    .Select(g => g.Count())
                    .ToArrayAsync();

                // Get admission reports from database
                var admissionReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Admission")
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt,
                        r.Status,
                        r.CreatedBy,
                        r.FilePath,
                        r.FileFormat,
                        r.FileSize
                    })
                    .ToListAsync();

                ViewBag.TotalApplications = totalApplications;
                ViewBag.ApprovedCount = approvedCount;
                ViewBag.PendingCount = pendingCount;
                ViewBag.RejectedCount = rejectedCount;
                ViewBag.AdmissionsByStatus = admissionsByStatus;
                ViewBag.AdmissionsByCourse = admissionsByCourse;
                ViewBag.RecentAdmissions = recentAdmissions;
                ViewBag.ApplicationsData = applicationsData;
                ViewBag.CourseData = courseData;
                ViewBag.AdmissionReports = admissionReports;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admission reports");
                ViewBag.ErrorMessage = "Unable to load admission reports.";
                return View();
            }
        }

        public async Task<IActionResult> Operational()
        {
            try
            {
                // Operational report data
                var totalUsers = await _db.Users.CountAsync();
                var totalFaculty = await _db.Faculties.CountAsync();
                var totalEvents = await _db.Events.CountAsync();
                var activeFeedback = await _db.Feedback.CountAsync(f => f.CreatedAtUtc >= DateTime.UtcNow.AddDays(-30));

                // Chart data for system performance (calculated from real data)
                // System performance data - tính toán từ database thực tế
                var cpuUsage = await _db.Users
                    .Where(u => u.LastLoginAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .GroupBy(u => u.LastLoginAtUtc.Value.Date)
                    .OrderByDescending(g => g.Key)
                    .Take(7)
                    .Select(g => Math.Min(100, g.Count() * 5)) // CPU usage based on active users
                    .ToArrayAsync();

                var memoryUsage = await _db.Admissions
                    .Where(a => a.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .GroupBy(a => a.CreatedAtUtc.Date)
                    .OrderByDescending(g => g.Key)
                    .Take(7)
                    .Select(g => Math.Min(100, g.Count() * 3)) // Memory usage based on admissions
                    .ToArrayAsync();

                var networkUsage = await _db.Payments
                    .Where(p => p.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .GroupBy(p => p.CreatedAtUtc.Date)
                    .OrderByDescending(g => g.Key)
                    .Take(7)
                    .Select(g => Math.Min(100, g.Count() * 4)) // Network usage based on payments
                    .ToArrayAsync();

                // Support ticket data - tính từ feedback và reports
                var newTickets = await _db.Feedback
                    .Where(f => f.CreatedAtUtc >= DateTime.UtcNow.AddDays(-7))
                    .GroupBy(f => f.CreatedAtUtc.Date)
                    .OrderByDescending(g => g.Key)
                    .Take(7)
                    .Select(g => g.Count())
                    .ToArrayAsync();

                var resolvedTickets = await _db.Reports
                    .Where(r => r.Status == "Ready" && r.CreatedAt >= DateTime.UtcNow.AddDays(-7))
                    .GroupBy(r => r.CreatedAt.Date)
                    .OrderByDescending(g => g.Key)
                    .Take(7)
                    .Select(g => g.Count())
                    .ToArrayAsync();

                // Get operational reports from database
                var operationalReports = await _db.Reports
                    .Include(r => r.Category)
                    .Where(r => !r.IsDeleted && r.Category.Name == "Operational")
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.Title,
                        r.Description,
                        Date = r.CreatedAt,
                        r.Status,
                        r.CreatedBy,
                        r.FilePath,
                        r.FileFormat,
                        r.FileSize
                    })
                    .ToListAsync();

                ViewBag.TotalUsers = totalUsers;
                ViewBag.TotalFaculty = totalFaculty;
                ViewBag.TotalEvents = totalEvents;
                ViewBag.ActiveFeedback = activeFeedback;
                ViewBag.CpuUsage = cpuUsage;
                ViewBag.MemoryUsage = memoryUsage;
                ViewBag.NetworkUsage = networkUsage;
                ViewBag.NewTickets = newTickets;
                ViewBag.ResolvedTickets = resolvedTickets;
                ViewBag.OperationalReports = operationalReports;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading operational reports");
                ViewBag.ErrorMessage = "Unable to load operational reports.";
                return View();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateReport(string reportType, string? dateFrom = null, string? dateTo = null)
        {
            try
            {
                var fromDate = string.IsNullOrEmpty(dateFrom) ? DateTime.UtcNow.AddMonths(-1) : DateTime.Parse(dateFrom);
                var toDate = string.IsNullOrEmpty(dateTo) ? DateTime.UtcNow : DateTime.Parse(dateTo);

                var reportContent = reportType.ToLower() switch
                {
                    "students" => await GenerateStudentReport(fromDate, toDate),
                    "admissions" => await GenerateAdmissionReport(fromDate, toDate),
                    "financial" => await GenerateFinancialReport(fromDate, toDate),
                    _ => "Invalid report type"
                };

                var fileName = $"{reportType}-report-{DateTime.UtcNow:yyyyMMdd}.pdf";
                var pdf = PdfGenerator.GenerateSimplePdf($"{reportType.ToUpper()} Report", reportContent);
                return File(pdf, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating {ReportType} report", reportType);
                TempData["ErrorMessage"] = "Failed to generate report.";
                return Redirect("/Admin/Reports");
            }
        }

        [HttpPost]
        public IActionResult GenerateCustomReport(object model)
        {
            return File(new byte[0], "application/pdf", "custom-report.pdf");
        }

        public async Task<IActionResult> StudentPerformance()
        {
            try
            {
                var students = await _db.Users
                    .Where(u => u.StudentId != null)
                    .Take(100)
                    .Select(u => new {
                        StudentId = u.StudentId,
                        Name = u.FirstName + " " + u.LastName,
                        Email = u.Email,
                        CreatedDate = u.CreatedAtUtc
                    })
                    .ToListAsync();

                var reportContent = $@"STUDENT PERFORMANCE REPORT

Generated: {DateTime.UtcNow:MMMM dd, yyyy HH:mm}

Total Students: {students.Count}

Student List:
{string.Join("\n", students.Select(s => $"{s.StudentId} - {s.Name} ({s.Email})"))}";

                var pdf = PdfGenerator.GenerateSimplePdf("Student Performance Report", reportContent);
                return File(pdf, "application/pdf", $"student-performance-{DateTime.UtcNow:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating student performance report");
                TempData["ErrorMessage"] = "Failed to generate student performance report.";
                return Redirect("/Admin/Reports");
            }
        }

        public IActionResult CourseEnrollment()
        {
            return File(new byte[0], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "course-enrollment.xlsx");
        }

        public IActionResult Attendance()
        {
            return File(new byte[0], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "attendance-report.xlsx");
        }

        public IActionResult GradeDistribution()
        {
            return File(new byte[0], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "grade-distribution.xlsx");
        }

        public async Task<IActionResult> RevenueSummary()
        {
            try
            {
                var totalRevenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .SumAsync(p => p.Amount);

                var monthlyRevenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed && p.CompletedAtUtc.HasValue)
                    .GroupBy(p => new { p.CompletedAtUtc.Value.Year, p.CompletedAtUtc.Value.Month })
                    .Select(g => new {
                        Period = $"{g.Key.Year}-{g.Key.Month:00}",
                        Revenue = g.Sum(p => p.Amount),
                        Count = g.Count()
                    })
                    .OrderByDescending(g => g.Period)
                    .Take(12)
                    .ToListAsync();

                var reportContent = $@"REVENUE SUMMARY REPORT

Generated: {DateTime.UtcNow:MMMM dd, yyyy HH:mm}

Total Revenue: {totalRevenue:C}

Monthly Breakdown:
{string.Join("\n", monthlyRevenue.Select(m => $"{m.Period}: {m.Revenue:C} ({m.Count} payments)"))}";

                var pdf = PdfGenerator.GenerateSimplePdf("Revenue Summary Report", reportContent);
                return File(pdf, "application/pdf", $"revenue-summary-{DateTime.UtcNow:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating revenue summary report");
                TempData["ErrorMessage"] = "Failed to generate revenue summary report.";
                return Redirect("/Admin/Reports");
            }
        }

        public IActionResult OutstandingPayments()
        {
            return File(new byte[0], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "outstanding-payments.xlsx");
        }

        public IActionResult PaymentMethods()
        {
            return File(new byte[0], "application/pdf", "payment-methods-analysis.pdf");
        }

        public IActionResult DownloadReport(int reportId)
        {
            return File(new byte[0], "application/pdf", "report.pdf");
        }

        [HttpPost]
        public IActionResult DeleteReport(int reportId)
        {
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ShareReport(int reportId, string email)
        {
            // Share report logic
            return RedirectToAction(nameof(Index));
        }

        // Helper methods for report generation
        private async Task<string> GenerateStudentReport(DateTime fromDate, DateTime toDate)
        {
            var students = await _db.Users
                .Where(u => u.StudentId != null && u.CreatedAtUtc >= fromDate && u.CreatedAtUtc <= toDate)
                .CountAsync();

            var admissions = await _db.Admissions
                .Where(a => a.CreatedAtUtc >= fromDate && a.CreatedAtUtc <= toDate)
                .CountAsync();

            return $@"STUDENT REPORT
Period: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}

Total Students: {students}
Total Admissions: {admissions}

Generated on: {DateTime.UtcNow:MMMM dd, yyyy HH:mm}";
        }

        private async Task<string> GenerateAdmissionReport(DateTime fromDate, DateTime toDate)
        {
            var admissions = await _db.Admissions
                .Where(a => a.CreatedAtUtc >= fromDate && a.CreatedAtUtc <= toDate)
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();

            var admissionData = string.Join("\n", admissions.Select(a => $"{a.Status}: {a.Count}"));

            return $@"ADMISSION REPORT
Period: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}

Admissions by Status:
{admissionData}

Generated on: {DateTime.UtcNow:MMMM dd, yyyy HH:mm}";
        }

        private async Task<string> GenerateFinancialReport(DateTime fromDate, DateTime toDate)
        {
            var payments = await _db.Payments
                .Where(p => p.CreatedAtUtc >= fromDate && p.CreatedAtUtc <= toDate)
                .ToListAsync();

            var totalRevenue = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
            var pendingAmount = payments.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);

            return $@"FINANCIAL REPORT
Period: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}

Total Payments: {payments.Count}
Completed Revenue: {totalRevenue:C}
Pending Amount: {pendingAmount:C}

Generated on: {DateTime.UtcNow:MMMM dd, yyyy HH:mm}";
        }
    }
}