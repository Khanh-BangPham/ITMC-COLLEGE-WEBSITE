using Microsoft.AspNetCore.Http;
using System.IO;

namespace ITMCollegeWebsite.Services
{
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileUploadService> _logger;
        private readonly string _uploadsPath;

        public FileUploadService(IWebHostEnvironment environment, ILogger<FileUploadService> logger)
        {
            _environment = environment;
            _logger = logger;
            _uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
            
            // Ensure uploads directory exists
            if (!Directory.Exists(_uploadsPath))
            {
                Directory.CreateDirectory(_uploadsPath);
            }
        }

        public async Task<(bool Success, string Message, string? FilePath)> UploadFileAsync(IFormFile file, string studentId, string fileType)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return (false, "No file selected", null);
                }

                // Validate file type based on fileType
                string[] allowedTypes = GetAllowedTypesForFileType(fileType);
                if (!IsValidFileType(file, allowedTypes))
                {
                    return (false, $"Invalid file type. Allowed types: {string.Join(", ", allowedTypes)}", null);
                }

                // Validate file size
                if (!IsValidFileSize(file))
                {
                    return (false, "File size exceeds 5MB limit", null);
                }

                // Create student directory
                string studentDir = GetStudentDocumentsPath(studentId);
                if (!Directory.Exists(studentDir))
                {
                    Directory.CreateDirectory(studentDir);
                }

                // Generate unique filename
                string extension = Path.GetExtension(file.FileName);
                string fileName = $"{fileType}_{Guid.NewGuid()}{extension}";
                string filePath = Path.Combine(studentDir, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Return relative path for storing in database
                string relativePath = Path.GetRelativePath(_environment.WebRootPath, filePath).Replace('\\', '/');
                
                _logger.LogInformation($"File uploaded successfully: {fileName} for student {studentId}");
                return (true, "File uploaded successfully", relativePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading file for student {studentId}");
                return (false, "An error occurred while uploading the file", null);
            }
        }

        public async Task<List<(bool Success, string Message, string? FilePath)>> UploadMultipleFilesAsync(IFormFileCollection files, string studentId, string fileType)
        {
            var results = new List<(bool Success, string Message, string? FilePath)>();
            
            foreach (var file in files)
            {
                var result = await UploadFileAsync(file, studentId, $"{fileType}_{results.Count + 1}");
                results.Add(result);
            }
            
            return results;
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                string fullPath = Path.Combine(_environment.WebRootPath, filePath.Replace('/', '\\'));
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    _logger.LogInformation($"File deleted: {filePath}");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting file: {filePath}");
                return false;
            }
        }

        public async Task<bool> DeleteStudentFilesAsync(string studentId)
        {
            try
            {
                string studentDir = GetStudentDocumentsPath(studentId);
                if (Directory.Exists(studentDir))
                {
                    Directory.Delete(studentDir, true);
                    _logger.LogInformation($"Student files deleted: {studentId}");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting student files: {studentId}");
                return false;
            }
        }

        public string GetStudentDocumentsPath(string studentId)
        {
            return Path.Combine(_uploadsPath, "admissions", studentId);
        }

        public bool IsValidFileType(IFormFile file, string[] allowedTypes)
        {
            string extension = Path.GetExtension(file.FileName)?.ToLower();
            return allowedTypes.Contains(extension);
        }

        public bool IsValidFileSize(IFormFile file, long maxSizeInBytes = 5 * 1024 * 1024)
        {
            return file.Length <= maxSizeInBytes;
        }

        private string[] GetAllowedTypesForFileType(string fileType)
        {
            return fileType.ToLower() switch
            {
                "transcript" => new[] { ".pdf", ".jpg", ".jpeg", ".png" },
                "identity" => new[] { ".pdf", ".jpg", ".jpeg", ".png" },
                "photo" => new[] { ".jpg", ".jpeg", ".png" },
                "certificate" => new[] { ".pdf", ".jpg", ".jpeg", ".png" },
                "sop" => new[] { ".pdf", ".doc", ".docx" },
                _ => new[] { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" }
            };
        }
    }
}
