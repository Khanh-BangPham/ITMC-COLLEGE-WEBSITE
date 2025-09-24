using Microsoft.AspNetCore.Http;

namespace ITMCollegeWebsite.Services
{
    public interface IImageUploadService
    {
        Task<string?> UploadImageAsync(IFormFile file, string folder);
        Task<bool> DeleteImageAsync(string imagePath);
        bool IsValidImageFile(IFormFile file);
        string GetImageUrl(string? imagePath);
        Task<string?> ResizeImageAsync(string imagePath, int maxWidth, int maxHeight);
    }
}
