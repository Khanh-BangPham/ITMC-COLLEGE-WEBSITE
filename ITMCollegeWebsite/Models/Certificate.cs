using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum CertificateStatus
    {
        Available = 1,
        Applied = 2,
        InProgress = 3,
        Completed = 4,
        Awarded = 5,
        Expired = 6
    }

    public enum CertificateCategory
    {
        Programming = 1,
        Database = 2,
        WebDevelopment = 3,
        ProjectManagement = 4,
        CloudComputing = 5,
        DataScience = 6,
        CyberSecurity = 7,
        MobileApps = 8,
        Other = 9
    }

    public enum DifficultyLevel
    {
        Beginner = 1,
        Intermediate = 2,
        Advanced = 3,
        Expert = 4
    }

    public class Certificate : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public CertificateCategory Category { get; set; } = CertificateCategory.Other;

        public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;

        [Required]
        public int DurationWeeks { get; set; }

        [MaxLength(2000)]
        public string Prerequisites { get; set; } = string.Empty;

        [MaxLength(500)]
        public string ImagePath { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime? ExpiryDate { get; set; }

        public ICollection<StudentCertificate> StudentCertificates { get; set; } = new List<StudentCertificate>();
    }

    public class StudentCertificate : BaseEntity
    {
        [Required]
        public Guid CertificateId { get; set; }
        public Certificate? Certificate { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        public CertificateStatus Status { get; set; } = CertificateStatus.Applied;

        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? AwardedAt { get; set; }

        [MaxLength(100)]
        public string CertificateCode { get; set; } = string.Empty;

        [MaxLength(500)]
        public string CertificateFilePath { get; set; } = string.Empty;

        public decimal? Score { get; set; }

        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
    }
}