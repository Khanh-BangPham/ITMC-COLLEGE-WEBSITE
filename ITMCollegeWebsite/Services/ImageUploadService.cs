using Microsoft.AspNetCore.Http;
using System.Drawing;
using System.Drawing.Imaging;

namespace ITMCollegeWebsite.Services
{
    public class ImageUploadService : IImageUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImageUploadService> _logger;
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private readonly long _maxFileSize = 5 * 1024 * 1024; // 5MB

        public ImageUploadService(IWebHostEnvironment environment, ILogger<ImageUploadService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<string?> UploadImageAsync(IFormFile file, string folder)
        {
            try
            {
                if (!IsValidImageFile(file))
                    return null;

                // Tạo thư mục nếu chưa tồn tại
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", folder);
                Directory.CreateDirectory(uploadsPath);

                // Tạo tên file unique
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLower()}";
                var filePath = Path.Combine(uploadsPath, fileName);

                // Lưu file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Trả về đường dẫn tương đối
                return Path.Combine("uploads", folder, fileName).Replace('\\', '/');
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading image");
                return null;
            }
        }

        public async Task<bool> DeleteImageAsync(string imagePath)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                    return true;

                var fullPath = Path.Combine(_environment.WebRootPath, imagePath);
                
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image: {ImagePath}", imagePath);
                return false;
            }
        }

        public bool IsValidImageFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            if (file.Length > _maxFileSize)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLower();
            return _allowedExtensions.Contains(extension);
        }

        public string GetImageUrl(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return "/images/placeholder.jpg";

            return $"/{imagePath}";
        }

        public async Task<string?> ResizeImageAsync(string imagePath, int maxWidth, int maxHeight)
        {
            try
            {
                var fullPath = Path.Combine(_environment.WebRootPath, imagePath);
                
                if (!File.Exists(fullPath))
                    return null;

                using (var originalImage = Image.FromFile(fullPath))
                {
                    // Tính toán kích thước mới
                    var ratio = Math.Min((double)maxWidth / originalImage.Width, (double)maxHeight / originalImage.Height);
                    var newWidth = (int)(originalImage.Width * ratio);
                    var newHeight = (int)(originalImage.Height * ratio);

                    using (var resizedImage = new Bitmap(newWidth, newHeight))
                    {
                        using (var graphics = Graphics.FromImage(resizedImage))
                        {
                            graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                            graphics.DrawImage(originalImage, 0, 0, newWidth, newHeight);
                        }

                        // Tạo tên file mới cho ảnh đã resize
                        var directory = Path.GetDirectoryName(imagePath);
                        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(imagePath);
                        var extension = Path.GetExtension(imagePath);
                        var resizedFileName = $"{fileNameWithoutExtension}_resized{extension}";
                        var resizedPath = Path.Combine(directory!, resizedFileName).Replace('\\', '/');
                        var resizedFullPath = Path.Combine(_environment.WebRootPath, resizedPath);

                        // Lưu ảnh đã resize
                        resizedImage.Save(resizedFullPath, ImageFormat.Jpeg);
                        
                        return resizedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resizing image: {ImagePath}", imagePath);
                return null;
            }
        }
    }
}
