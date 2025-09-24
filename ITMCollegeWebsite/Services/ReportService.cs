using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public class ReportService : IReportService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<ReportService> _logger;

        public ReportService(AppDbContext db, ILogger<ReportService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<byte[]> GenerateAdmissionsReportPdfAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _db.Admissions.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(a => a.ApplicationDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(a => a.ApplicationDate <= toDate.Value);

            var admissions = await query
                .Include(a => a.Course)
                .ThenInclude(c => c.Department)
                .OrderByDescending(a => a.ApplicationDate)
                .ToListAsync();

            var html = GenerateAdmissionsHtml(admissions, fromDate, toDate);
            return PdfGenerator.GeneratePdfFromHtml("Admissions Report", html);
        }

        public async Task<byte[]> GenerateAdmissionsReportExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _db.Admissions.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(a => a.ApplicationDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(a => a.ApplicationDate <= toDate.Value);

            var admissions = await query
                .Include(a => a.Course)
                .ThenInclude(c => c.Department)
                .OrderByDescending(a => a.ApplicationDate)
                .ToListAsync();

            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("Admissions Report");

            // Headers
            worksheet.Cells[1, 1].Value = "Student ID";
            worksheet.Cells[1, 2].Value = "Name";
            worksheet.Cells[1, 3].Value = "Email";
            worksheet.Cells[1, 4].Value = "Course";
            worksheet.Cells[1, 5].Value = "Department";
            worksheet.Cells[1, 6].Value = "Application Date";
            worksheet.Cells[1, 7].Value = "Status";
            worksheet.Cells[1, 8].Value = "Merit Score";

            // Style headers
            using (var range = worksheet.Cells[1, 1, 1, 8])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
            }

            // Data
            for (int i = 0; i < admissions.Count; i++)
            {
                var row = i + 2;
                var admission = admissions[i];

                worksheet.Cells[row, 1].Value = admission.StudentId;
                worksheet.Cells[row, 2].Value = $"{admission.FirstName} {admission.LastName}";
                worksheet.Cells[row, 3].Value = admission.Email;
                worksheet.Cells[row, 4].Value = admission.Course?.Name ?? admission.CourseCode;
                worksheet.Cells[row, 5].Value = admission.Course?.Department?.Name ?? "";
                worksheet.Cells[row, 6].Value = admission.ApplicationDate;
                worksheet.Cells[row, 7].Value = admission.Status.ToString();
                worksheet.Cells[row, 8].Value = admission.MeritScore;
            }

            worksheet.Cells.AutoFitColumns();
            return package.GetAsByteArray();
        }

        public async Task<byte[]> GeneratePaymentsReportPdfAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _db.Payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt <= toDate.Value);

            var payments = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var html = GeneratePaymentsHtml(payments, fromDate, toDate);
            return PdfGenerator.GeneratePdfFromHtml("Payments Report", html);
        }

        public async Task<byte[]> GeneratePaymentsReportExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _db.Payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt <= toDate.Value);

            var payments = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("Payments Report");

            // Headers
            worksheet.Cells[1, 1].Value = "Payment ID";
            worksheet.Cells[1, 2].Value = "Student ID";
            worksheet.Cells[1, 3].Value = "Email";
            worksheet.Cells[1, 4].Value = "Amount";
            worksheet.Cells[1, 5].Value = "Currency";
            worksheet.Cells[1, 6].Value = "Status";
            worksheet.Cells[1, 7].Value = "Payment Date";
            worksheet.Cells[1, 8].Value = "Completed Date";

            // Style headers
            using (var range = worksheet.Cells[1, 1, 1, 8])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(Color.LightGreen);
            }

            // Data
            for (int i = 0; i < payments.Count; i++)
            {
                var row = i + 2;
                var payment = payments[i];

                worksheet.Cells[row, 1].Value = payment.PaymentId;
                worksheet.Cells[row, 2].Value = payment.StudentId;
                worksheet.Cells[row, 3].Value = payment.Email;
                worksheet.Cells[row, 4].Value = payment.Amount;
                worksheet.Cells[row, 5].Value = payment.Currency;
                worksheet.Cells[row, 6].Value = payment.Status.ToString();
                worksheet.Cells[row, 7].Value = payment.CreatedAt;
                worksheet.Cells[row, 8].Value = payment.CompletedAtUtc;
            }

            worksheet.Cells.AutoFitColumns();
            return package.GetAsByteArray();
        }

        public async Task<byte[]> GenerateMeritListPdfAsync(string? courseCode = null)
        {
            var query = _db.MeritList.AsQueryable();

            if (!string.IsNullOrEmpty(courseCode))
            {
                var admissions = await _db.Admissions
                    .Where(a => a.CourseCode == courseCode && a.Status == AdmissionStatus.Enrolled)
                    .Select(a => a.StudentId)
                    .ToListAsync();

                query = query.Where(m => admissions.Contains(m.StudentId));
            }

            var meritList = await query
                .Where(m => m.Published)
                .OrderByDescending(m => m.Score)
                .ToListAsync();

            var html = GenerateMeritListHtml(meritList, courseCode);
            return PdfGenerator.GeneratePdfFromHtml("Merit List", html);
        }

        public async Task<byte[]> GenerateMeritListExcelAsync(string? courseCode = null)
        {
            var query = _db.MeritList.AsQueryable();

            if (!string.IsNullOrEmpty(courseCode))
            {
                var admissions = await _db.Admissions
                    .Where(a => a.CourseCode == courseCode && a.Status == AdmissionStatus.Enrolled)
                    .Select(a => a.StudentId)
                    .ToListAsync();

                query = query.Where(m => admissions.Contains(m.StudentId));
            }

            var meritList = await query
                .Where(m => m.Published)
                .OrderByDescending(m => m.Score)
                .ToListAsync();

            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("Merit List");

            // Headers
            worksheet.Cells[1, 1].Value = "Rank";
            worksheet.Cells[1, 2].Value = "Student ID";
            worksheet.Cells[1, 3].Value = "Student Name";
            worksheet.Cells[1, 4].Value = "Score";

            // Style headers
            using (var range = worksheet.Cells[1, 1, 1, 4])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(Color.Gold);
            }

            // Data
            for (int i = 0; i < meritList.Count; i++)
            {
                var row = i + 2;
                var merit = meritList[i];

                worksheet.Cells[row, 1].Value = i + 1; // Rank
                worksheet.Cells[row, 2].Value = merit.StudentId;
                worksheet.Cells[row, 3].Value = merit.StudentName;
                worksheet.Cells[row, 4].Value = merit.Score;
            }

            worksheet.Cells.AutoFitColumns();
            return package.GetAsByteArray();
        }

        public async Task<byte[]> GenerateEnrolledStudentsReportPdfAsync(string? courseCode = null)
        {
            var query = _db.Admissions
                .Where(a => a.Status == AdmissionStatus.Enrolled)
                .Include(a => a.Course)
                .ThenInclude(c => c.Department)
                .AsQueryable();

            if (!string.IsNullOrEmpty(courseCode))
                query = query.Where(a => a.CourseCode == courseCode);

            var students = await query
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ToListAsync();

            var html = GenerateEnrolledStudentsHtml(students, courseCode);
            return PdfGenerator.GeneratePdfFromHtml("Enrolled Students Report", html);
        }

        public async Task<byte[]> GenerateEnrolledStudentsReportExcelAsync(string? courseCode = null)
        {
            var query = _db.Admissions
                .Where(a => a.Status == AdmissionStatus.Enrolled)
                .Include(a => a.Course)
                .ThenInclude(c => c.Department)
                .AsQueryable();

            if (!string.IsNullOrEmpty(courseCode))
                query = query.Where(a => a.CourseCode == courseCode);

            var students = await query
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ToListAsync();

            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("Enrolled Students");

            // Headers
            worksheet.Cells[1, 1].Value = "Student ID";
            worksheet.Cells[1, 2].Value = "Name";
            worksheet.Cells[1, 3].Value = "Email";
            worksheet.Cells[1, 4].Value = "Phone";
            worksheet.Cells[1, 5].Value = "Course";
            worksheet.Cells[1, 6].Value = "Department";
            worksheet.Cells[1, 7].Value = "Enrollment Date";

            // Style headers
            using (var range = worksheet.Cells[1, 1, 1, 7])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(Color.LightCoral);
            }

            // Data
            for (int i = 0; i < students.Count; i++)
            {
                var row = i + 2;
                var student = students[i];

                worksheet.Cells[row, 1].Value = student.StudentId;
                worksheet.Cells[row, 2].Value = $"{student.FirstName} {student.LastName}";
                worksheet.Cells[row, 3].Value = student.Email;
                worksheet.Cells[row, 4].Value = student.Phone;
                worksheet.Cells[row, 5].Value = student.Course?.Name ?? student.CourseCode;
                worksheet.Cells[row, 6].Value = student.Course?.Department?.Name ?? "";
                worksheet.Cells[row, 7].Value = student.ApplicationDate;
            }

            worksheet.Cells.AutoFitColumns();
            return package.GetAsByteArray();
        }

        public async Task<byte[]> GenerateBlankAdmissionFormPdfAsync()
        {
            var courses = await _db.Courses
                .Include(c => c.Department)
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            var html = GenerateBlankAdmissionFormHtml(courses);
            return PdfGenerator.GeneratePdfFromHtml("ITM College Admission Form", html);
        }

        private string GenerateAdmissionsHtml(List<Admission> admissions, DateTime? fromDate, DateTime? toDate)
        {
            var dateRange = "";
            if (fromDate.HasValue || toDate.HasValue)
            {
                dateRange = $"<p>Period: {fromDate?.ToString("yyyy-MM-dd") ?? "Start"} to {toDate?.ToString("yyyy-MM-dd") ?? "End"}</p>";
            }

            var rows = string.Join("", admissions.Select(a => $@"
                <tr>
                    <td>{a.StudentId}</td>
                    <td>{a.FirstName} {a.LastName}</td>
                    <td>{a.Email}</td>
                    <td>{a.Course?.Name ?? a.CourseCode}</td>
                    <td>{a.Course?.Department?.Name ?? ""}</td>
                    <td>{a.ApplicationDate:yyyy-MM-dd}</td>
                    <td>{a.Status}</td>
                    <td>{a.MeritScore:F2}</td>
                </tr>"));

            return $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; }}
                        table {{ width: 100%; border-collapse: collapse; }}
                        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
                        th {{ background-color: #f2f2f2; }}
                        h1 {{ color: #333; }}
                    </style>
                </head>
                <body>
                    <h1>ITM College - Admissions Report</h1>
                    {dateRange}
                    <p>Total Applications: {admissions.Count}</p>
                    <table>
                        <tr>
                            <th>Student ID</th>
                            <th>Name</th>
                            <th>Email</th>
                            <th>Course</th>
                            <th>Department</th>
                            <th>Application Date</th>
                            <th>Status</th>
                            <th>Merit Score</th>
                        </tr>
                        {rows}
                    </table>
                </body>
                </html>";
        }

        private string GeneratePaymentsHtml(List<Payment> payments, DateTime? fromDate, DateTime? toDate)
        {
            var dateRange = "";
            if (fromDate.HasValue || toDate.HasValue)
            {
                dateRange = $"<p>Period: {fromDate?.ToString("yyyy-MM-dd") ?? "Start"} to {toDate?.ToString("yyyy-MM-dd") ?? "End"}</p>";
            }

            var totalAmount = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);

            var rows = string.Join("", payments.Select(p => $@"
                <tr>
                    <td>{p.PaymentId}</td>
                    <td>{p.StudentId}</td>
                    <td>{p.Email}</td>
                    <td>{p.Amount:C}</td>
                    <td>{p.Currency}</td>
                    <td>{p.Status}</td>
                    <td>{p.CreatedAt:yyyy-MM-dd HH:mm}</td>
                    <td>{p.CompletedAtUtc?.ToString("yyyy-MM-dd HH:mm") ?? "-"}</td>
                </tr>"));

            return $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; }}
                        table {{ width: 100%; border-collapse: collapse; }}
                        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
                        th {{ background-color: #f2f2f2; }}
                        h1 {{ color: #333; }}
                    </style>
                </head>
                <body>
                    <h1>ITM College - Payments Report</h1>
                    {dateRange}
                    <p>Total Payments: {payments.Count}</p>
                    <p>Total Revenue: {totalAmount:C}</p>
                    <table>
                        <tr>
                            <th>Payment ID</th>
                            <th>Student ID</th>
                            <th>Email</th>
                            <th>Amount</th>
                            <th>Currency</th>
                            <th>Status</th>
                            <th>Payment Date</th>
                            <th>Completed Date</th>
                        </tr>
                        {rows}
                    </table>
                </body>
                </html>";
        }

        private string GenerateMeritListHtml(List<MeritListItem> meritList, string? courseCode)
        {
            var courseFilter = !string.IsNullOrEmpty(courseCode) ? $"<p>Course: {courseCode}</p>" : "";

            var rows = string.Join("", meritList.Select((m, index) => $@"
                <tr>
                    <td>{index + 1}</td>
                    <td>{m.StudentId}</td>
                    <td>{m.StudentName}</td>
                    <td>{m.Score:F2}</td>
                </tr>"));

            return $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; }}
                        table {{ width: 100%; border-collapse: collapse; }}
                        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: center; }}
                        th {{ background-color: #gold; }}
                        h1 {{ color: #333; text-align: center; }}
                    </style>
                </head>
                <body>
                    <h1>ITM College - Merit List</h1>
                    {courseFilter}
                    <p>Total Students: {meritList.Count}</p>
                    <table>
                        <tr>
                            <th>Rank</th>
                            <th>Student ID</th>
                            <th>Student Name</th>
                            <th>Score</th>
                        </tr>
                        {rows}
                    </table>
                </body>
                </html>";
        }

        private string GenerateEnrolledStudentsHtml(List<Admission> students, string? courseCode)
        {
            var courseFilter = !string.IsNullOrEmpty(courseCode) ? $"<p>Course: {courseCode}</p>" : "";

            var rows = string.Join("", students.Select(s => $@"
                <tr>
                    <td>{s.StudentId}</td>
                    <td>{s.FirstName} {s.LastName}</td>
                    <td>{s.Email}</td>
                    <td>{s.Phone}</td>
                    <td>{s.Course?.Name ?? s.CourseCode}</td>
                    <td>{s.Course?.Department?.Name ?? ""}</td>
                    <td>{s.ApplicationDate:yyyy-MM-dd}</td>
                </tr>"));

            return $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; }}
                        table {{ width: 100%; border-collapse: collapse; }}
                        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
                        th {{ background-color: #f2f2f2; }}
                        h1 {{ color: #333; }}
                    </style>
                </head>
                <body>
                    <h1>ITM College - Enrolled Students Report</h1>
                    {courseFilter}
                    <p>Total Enrolled Students: {students.Count}</p>
                    <table>
                        <tr>
                            <th>Student ID</th>
                            <th>Name</th>
                            <th>Email</th>
                            <th>Phone</th>
                            <th>Course</th>
                            <th>Department</th>
                            <th>Enrollment Date</th>
                        </tr>
                        {rows}
                    </table>
                </body>
                </html>";
        }

        private string GenerateBlankAdmissionFormHtml(List<Course> courses)
        {
            var courseOptions = string.Join("", courses.Select(c =>
                $"☐ {c.Name} ({c.Code}) - {c.Department?.Name} - Duration: {c.DurationMonths} months - Fee: ${c.Fee:F2}"));

            return $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; margin: 40px; }}
                        .form-section {{ margin-bottom: 30px; }}
                        .form-row {{ margin-bottom: 15px; }}
                        .form-label {{ font-weight: bold; display: inline-block; width: 150px; }}
                        .form-line {{ border-bottom: 1px solid #000; display: inline-block; width: 300px; }}
                        h1 {{ text-align: center; color: #333; }}
                        h2 {{ color: #666; border-bottom: 2px solid #333; }}
                        .checkbox {{ margin: 10px 0; }}
                        .signature {{ margin-top: 50px; }}
                    </style>
                </head>
                <body>
                    <h1>ITM COLLEGE</h1>
                    <h1>ADMISSION APPLICATION FORM</h1>

                    <div class='form-section'>
                        <h2>Personal Information</h2>
                        <div class='form-row'>
                            <span class='form-label'>First Name:</span>
                            <span class='form-line'></span>
                            <span style='margin-left: 50px;' class='form-label'>Last Name:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Email:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Phone:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Date of Birth:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Address:</span>
                            <span class='form-line'></span>
                        </div>
                    </div>

                    <div class='form-section'>
                        <h2>Course Selection</h2>
                        <p>Please select the course you wish to apply for:</p>
                        {courseOptions}
                    </div>

                    <div class='form-section'>
                        <h2>Previous Education</h2>
                        <div class='form-row'>
                            <span class='form-label'>Institution:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Qualification:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Year Completed:</span>
                            <span class='form-line'></span>
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Grade/Score:</span>
                            <span class='form-line'></span>
                        </div>
                    </div>

                    <div class='form-section'>
                        <h2>Additional Information</h2>
                        <div class='checkbox'>
                            ☐ I participate in sports activities
                        </div>
                        <div class='form-row'>
                            <span class='form-label'>Sports Details:</span>
                            <span class='form-line'></span>
                        </div>
                    </div>

                    <div class='form-section'>
                        <h2>Required Documents</h2>
                        <p>Please attach the following documents:</p>
                        <div class='checkbox'>☐ Academic Transcripts</div>
                        <div class='checkbox'>☐ Identity Document (Passport/ID Card)</div>
                        <div class='checkbox'>☐ Passport-size Photograph</div>
                        <div class='checkbox'>☐ Certificates (if any)</div>
                        <div class='checkbox'>☐ Statement of Purpose (optional)</div>
                    </div>

                    <div class='signature'>
                        <div class='form-row'>
                            <span class='form-label'>Applicant Signature:</span>
                            <span class='form-line'></span>
                            <span style='margin-left: 50px;' class='form-label'>Date:</span>
                            <span class='form-line'></span>
                        </div>
                    </div>

                    <p style='margin-top: 30px; font-size: 12px; color: #666;'>
                        Please submit this completed form along with all required documents to ITM College Admissions Office
                        or apply online at our website.
                    </p>
                </body>
                </html>";
        }
    }
}