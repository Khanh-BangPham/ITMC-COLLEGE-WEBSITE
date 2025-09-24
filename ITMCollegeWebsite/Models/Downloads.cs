using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum DownloadCategory
    {
        AcademicForms = 1,
        Templates = 2,
        Software = 3,
        Certificates = 4,
        Documents = 5,
        Other = 6
    }

    public enum FileType
    {
        PDF = 1,
        DOCX = 2,
        PPTX = 3,
        ZIP = 4,
        EXE = 5,
        JPG = 6,
        PNG = 7,
        Other = 8
    }

    public class DownloadFile : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public DownloadCategory Category { get; set; } = DownloadCategory.Other;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string OriginalFileName { get; set; } = string.Empty;

        public FileType FileType { get; set; } = FileType.Other;

        [MaxLength(50)]
        public string FileFormat { get; set; } = string.Empty;

        public long FileSize { get; set; }

        [MaxLength(50)]
        public string Version { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Platform { get; set; } = string.Empty;

        [MaxLength(100)]
        public string License { get; set; } = string.Empty;

        public int DownloadCount { get; set; } = 0;

        public bool IsRecommended { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public bool IsRequired { get; set; } = false;

        [MaxLength(1000)]
        public string Tags { get; set; } = string.Empty;

        public ICollection<DownloadHistory> DownloadHistories { get; set; } = new List<DownloadHistory>();
    }

    public class DownloadHistory : BaseEntity
    {
        [Required]
        public Guid DownloadFileId { get; set; }
        public DownloadFile? DownloadFile { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        [Required]
        public DateTime DownloadedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(200)]
        public string UserAgent { get; set; } = string.Empty;

        [MaxLength(45)]
        public string IpAddress { get; set; } = string.Empty;
    }

    public class SoftwareDownload : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Version { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Size { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Platform { get; set; } = string.Empty;

        [MaxLength(100)]
        public string License { get; set; } = string.Empty;

        public int DownloadCount { get; set; } = 0;

        public bool IsRecommended { get; set; } = false;

        [MaxLength(500)]
        public string DownloadUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string ImagePath { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}
