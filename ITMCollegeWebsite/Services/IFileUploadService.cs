using Microsoft.AspNetCore.Http;

namespace ITMCollegeWebsite.Services
{
    public interface IFileUploadService
    {
        Task<(bool Success, string Message, string? FilePath)> UploadFileAsync(IFormFile file, string studentId, string fileType);
        Task<List<(bool Success, string Message, string? FilePath)>> UploadMultipleFilesAsync(IFormFileCollection files, string studentId, string fileType);
        Task<bool> DeleteFileAsync(string filePath);
        Task<bool> DeleteStudentFilesAsync(string studentId);
        string GetStudentDocumentsPath(string studentId);
        bool IsValidFileType(IFormFile file, string[] allowedTypes);
        bool IsValidFileSize(IFormFile file, long maxSizeInBytes = 5 * 1024 * 1024); // 5MB default
    }
}
