using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public interface IImageDownloadService
    {
        Task<string?> DownloadImageAsync(string imageUrl, string fileName, string subfolder = "");
        Task<bool> ImageExistsAsync(string relativePath);
    }

    public class ImageDownloadService : IImageDownloadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImageDownloadService> _logger;
        private readonly HttpClient _httpClient;

        public ImageDownloadService(IWebHostEnvironment environment, ILogger<ImageDownloadService> logger, HttpClient httpClient)
        {
            _environment = environment;
            _logger = logger;
            _httpClient = httpClient;
        }

        public async Task<string?> DownloadImageAsync(string imageUrl, string fileName, string subfolder = "")
        {
            try
            {
                var imagesPath = Path.Combine(_environment.WebRootPath, "images");
                if (!string.IsNullOrEmpty(subfolder))
                {
                    imagesPath = Path.Combine(imagesPath, subfolder);
                }

                // Ensure directory exists
                Directory.CreateDirectory(imagesPath);

                var fullPath = Path.Combine(imagesPath, fileName);
                var relativePath = Path.Combine("images", subfolder, fileName).Replace('\\', '/');

                // Check if file already exists
                if (File.Exists(fullPath))
                {
                    _logger.LogInformation("Image already exists: {RelativePath}", relativePath);
                    return relativePath;
                }

                // Download image
                var response = await _httpClient.GetAsync(imageUrl);
                if (response.IsSuccessStatusCode)
                {
                    using var stream = await response.Content.ReadAsStreamAsync();
                    using var fileStream = new FileStream(fullPath, FileMode.Create);
                    await stream.CopyToAsync(fileStream);

                    _logger.LogInformation("Downloaded image: {ImageUrl} -> {RelativePath}", imageUrl, relativePath);
                    return relativePath;
                }
                else
                {
                    _logger.LogWarning("Failed to download image from {ImageUrl}, Status: {StatusCode}", imageUrl, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading image from {ImageUrl}", imageUrl);
                return null;
            }
        }

        public Task<bool> ImageExistsAsync(string relativePath)
        {
            var fullPath = Path.Combine(_environment.WebRootPath, relativePath);
            return Task.FromResult(File.Exists(fullPath));
        }
    }
}