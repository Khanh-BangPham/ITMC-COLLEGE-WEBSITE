using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum HandbookSection
    {
        AcademicPolicies = 1,
        StudentConduct = 2,
        CampusLife = 3,
        ITServices = 4,
        LibraryServices = 5,
        FinancialInformation = 6
    }

    public enum ContentType
    {
        Policy = 1,
        Procedure = 2,
        Information = 3,
        FAQ = 4,
        Contact = 5
    }

    public class HandbookContent : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public HandbookSection Section { get; set; }

        public ContentType Type { get; set; }

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;

        [MaxLength(100)]
        public string Icon { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Keywords { get; set; } = string.Empty;

        public DateTime LastReviewedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(200)]
        public string ReviewedBy { get; set; } = string.Empty;
    }

    public class FAQ : BaseEntity
    {
        [Required]
        [MaxLength(500)]
        public string Question { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Answer { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;

        [MaxLength(500)]
        public string Keywords { get; set; } = string.Empty;

        public int ViewCount { get; set; } = 0;

        public bool IsHelpful { get; set; } = true;
    }

    public class EmergencyContact : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Available { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public bool IsEmergency { get; set; } = false;
    }
}