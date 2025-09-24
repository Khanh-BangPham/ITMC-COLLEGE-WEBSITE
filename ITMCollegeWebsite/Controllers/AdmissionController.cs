using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Controllers
{
    public class AdmissionController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILogger<AdmissionController> _logger;
        private readonly IFileUploadService _fileUpload;
        private readonly IReportService _reportService;

        public AdmissionController(AppDbContext db, ILogger<AdmissionController> logger, IFileUploadService fileUpload, IReportService reportService)
        {
            _db = db;
            _logger = logger;
            _fileUpload = fileUpload;
            _reportService = reportService;
        }

        [HttpGet]
        public IActionResult FinancialAid()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Apply()
        {
            // Load courses for dropdown
            var courses = await _db.Courses
                .Include(c => c.Department)
                .OrderBy(c => c.Name)
                .ToListAsync();
            
            // Load sessions for dropdown
            var sessions = await _db.Sessions
                .Where(s => s.IsActive)
                .OrderBy(s => s.StartDate)
                .ToListAsync();
            
            ViewBag.Courses = courses;
            ViewBag.Sessions = sessions;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCourses()
        {
            try
            {
                var courses = await _db.Courses
                    .Include(c => c.Department)
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .Select(c => new {
                        code = c.Code,
                        name = c.Name,
                        durationMonths = c.DurationMonths,
                        fee = c.Fee,
                        department = c.Department != null ? c.Department.Name : "General"
                    })
                    .ToListAsync();

                return Json(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading courses for admission form");
                return Json(new List<object>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(50_000_000)] // 50MB limit for multiple files
        public async Task<IActionResult> Apply(Admission model, 
            IFormFile? TranscriptFile, 
            IFormFile? IdentityFile, 
            IFormFile? PhotoFile, 
            List<IFormFile>? CertificateFiles, 
            IFormFile? SOPFile)
        {
            if (!ModelState.IsValid) return View(model);
            
            // Generate unique student ID
            model.StudentId = $"ITM{DateTime.UtcNow.Ticks % 1000000:000000}";
            model.Status = AdmissionStatus.Waiting;
            
            // Create initial admission record
            _db.Admissions.Add(model);
            await _db.SaveChangesAsync();
            
            // Handle file uploads
            var uploadResults = new List<string>();
            string documentsFolder = _fileUpload.GetStudentDocumentsPath(model.StudentId);
            
            try
            {
                // Upload transcript (required)
                if (TranscriptFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(TranscriptFile, model.StudentId, "transcript");
                    if (result.Success)
                    {
                        uploadResults.Add($"Transcript: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("TranscriptFile", result.Message);
                    }
                }
                
                // Upload identity document (required)
                if (IdentityFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(IdentityFile, model.StudentId, "identity");
                    if (result.Success)
                    {
                        uploadResults.Add($"Identity: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("IdentityFile", result.Message);
                    }
                }
                
                // Upload photo (required)
                if (PhotoFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(PhotoFile, model.StudentId, "photo");
                    if (result.Success)
                    {
                        uploadResults.Add($"Photo: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("PhotoFile", result.Message);
                    }
                }
                
                // Upload certificates (optional)
                if (CertificateFiles != null && CertificateFiles.Any())
                {
                    var formFileCollection = new FormFileCollection();
                    foreach (var file in CertificateFiles)
                    {
                        formFileCollection.Add(file);
                    }
                    var results = await _fileUpload.UploadMultipleFilesAsync(formFileCollection, model.StudentId, "certificate");
                    foreach (var result in results)
                    {
                        if (result.Success)
                        {
                            uploadResults.Add($"Certificate: {result.FilePath}");
                        }
                    }
                }
                
                // Upload SOP (optional)
                if (SOPFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(SOPFile, model.StudentId, "sop");
                    if (result.Success)
                    {
                        uploadResults.Add($"SOP: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("SOPFile", result.Message);
                    }
                }
                
                // Update admission record with documents folder
                model.DocumentsFolder = string.Join("|", uploadResults);
                _db.Admissions.Update(model);
                await _db.SaveChangesAsync();
                
                _logger.LogInformation($"Admission submitted successfully for {model.StudentId} with {uploadResults.Count} files");
                
                TempData["StudentId"] = model.StudentId;
                TempData["UploadedFiles"] = uploadResults.Count;
                return RedirectToAction("Applied");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing admission for {model.StudentId}");
                ModelState.AddModelError("", "An error occurred while processing your application. Please try again.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(50_000_000)] // 50MB limit for multiple files
        public async Task<IActionResult> SubmitApplication(Admission model, 
            IFormFile? TranscriptFile, 
            IFormFile? IdentityFile, 
            IFormFile? PhotoFile, 
            List<IFormFile>? CertificateFiles, 
            IFormFile? SOPFile)
        {
            if (!ModelState.IsValid) return View("Apply", model);
            
            // Generate unique student ID
            model.StudentId = $"ITM{DateTime.UtcNow.Ticks % 1000000:000000}";
            model.Status = AdmissionStatus.Waiting;
            
            // Create initial admission record
            _db.Admissions.Add(model);
            await _db.SaveChangesAsync();
            
            // Handle file uploads
            var uploadResults = new List<string>();
            string documentsFolder = _fileUpload.GetStudentDocumentsPath(model.StudentId);
            
            try
            {
                // Upload transcript (required)
                if (TranscriptFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(TranscriptFile, model.StudentId, "transcript");
                    if (result.Success)
                    {
                        uploadResults.Add($"Transcript: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("TranscriptFile", result.Message);
                    }
                }
                
                // Upload identity document (required)
                if (IdentityFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(IdentityFile, model.StudentId, "identity");
                    if (result.Success)
                    {
                        uploadResults.Add($"Identity: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("IdentityFile", result.Message);
                    }
                }
                
                // Upload photo (required)
                if (PhotoFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(PhotoFile, model.StudentId, "photo");
                    if (result.Success)
                    {
                        uploadResults.Add($"Photo: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("PhotoFile", result.Message);
                    }
                }
                
                // Upload certificates (optional)
                if (CertificateFiles != null && CertificateFiles.Any())
                {
                    var formFileCollection = new FormFileCollection();
                    foreach (var file in CertificateFiles)
                    {
                        formFileCollection.Add(file);
                    }
                    var results = await _fileUpload.UploadMultipleFilesAsync(formFileCollection, model.StudentId, "certificate");
                    foreach (var result in results)
                    {
                        if (result.Success)
                        {
                            uploadResults.Add($"Certificate: {result.FilePath}");
                        }
                    }
                }
                
                // Upload SOP (optional)
                if (SOPFile != null)
                {
                    var result = await _fileUpload.UploadFileAsync(SOPFile, model.StudentId, "sop");
                    if (result.Success)
                    {
                        uploadResults.Add($"SOP: {result.FilePath}");
                    }
                    else
                    {
                        ModelState.AddModelError("SOPFile", result.Message);
                    }
                }
                
                // Update admission record with documents folder
                model.DocumentsFolder = string.Join("|", uploadResults);
                _db.Admissions.Update(model);
                await _db.SaveChangesAsync();
                
                _logger.LogInformation($"Admission submitted successfully for {model.StudentId} with {uploadResults.Count} files");
                
                TempData["StudentId"] = model.StudentId;
                TempData["UploadedFiles"] = uploadResults.Count;
                return RedirectToAction("Applied");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing admission for {model.StudentId}");
                ModelState.AddModelError("", "An error occurred while processing your application. Please try again.");
                return View("Apply", model);
            }
        }

        public IActionResult Applied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Requirements()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Download()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> DownloadBlankFormPdf()
        {
            try
            {
                var pdfBytes = await _reportService.GenerateBlankAdmissionFormPdfAsync();
                return File(pdfBytes, "application/pdf", "ITM_College_Admission_Form.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating blank admission form PDF");
                return BadRequest("Error generating PDF form");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ViewDocument(string studentId, string fileName)
        {
            try
            {
                // Verify admission exists
                var admission = await _db.Admissions.FirstOrDefaultAsync(a => a.StudentId == studentId);
                if (admission == null)
                {
                    return NotFound("Admission not found");
                }

                // Construct file path
                string filePath = Path.Combine(_fileUpload.GetStudentDocumentsPath(studentId), fileName);
                
                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound("File not found");
                }

                // Determine content type
                string contentType = GetContentType(fileName);
                
                // Read file and return
                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error viewing document {fileName} for student {studentId}");
                return BadRequest("Error accessing file");
            }
        }

        private string GetContentType(string fileName)
        {
            string extension = Path.GetExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };
        }
    }
}
