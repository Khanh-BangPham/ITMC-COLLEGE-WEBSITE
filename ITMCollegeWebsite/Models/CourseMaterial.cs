using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum MaterialType
    {
        Document = 1,
        Video = 2,
        Presentation = 3,
        Audio = 4,
        Code = 5,
        Other = 6
    }

    public enum MaterialCategory
    {
        LectureNotes = 1,
        LabManual = 2,
        Assignment = 3,
        Tutorial = 4,
        Reference = 5,
        Slides = 6,
        Solutions = 7,
        Templates = 8,
        StudyGuide = 9,
        Other = 10
    }

    public class CourseMaterial : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public Guid SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        public string UploadedById { get; set; } = string.Empty;
        public User? UploadedBy { get; set; }

        public MaterialType Type { get; set; } = MaterialType.Document;

        public MaterialCategory Category { get; set; } = MaterialCategory.Other;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string FileName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string FileFormat { get; set; } = string.Empty;

        public long FileSize { get; set; }

        public int DownloadCount { get; set; } = 0;

        public int ViewCount { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        [MaxLength(1000)]
        public string Tags { get; set; } = string.Empty;

        public ICollection<MaterialFavorite> Favorites { get; set; } = new List<MaterialFavorite>();
        public ICollection<MaterialRead> ReadBy { get; set; } = new List<MaterialRead>();
    }

    public class MaterialFavorite : BaseEntity
    {
        [Required]
        public Guid MaterialId { get; set; }
        public CourseMaterial? Material { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }
    }

    public class MaterialRead : BaseEntity
    {
        [Required]
        public Guid MaterialId { get; set; }
        public CourseMaterial? Material { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public DateTime ReadAt { get; set; } = DateTime.UtcNow;
    }
}