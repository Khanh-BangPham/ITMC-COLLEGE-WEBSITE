using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum JobType
    {
        FullTime = 1,
        PartTime = 2,
        Internship = 3,
        Contract = 4,
        Freelance = 5
    }

    public enum ExperienceLevel
    {
        Entry = 1,
        Junior = 2,
        Mid = 3,
        Senior = 4,
        Executive = 5
    }

    public enum ApplicationStatus
    {
        Applied = 1,
        UnderReview = 2,
        Shortlisted = 3,
        Interviewed = 4,
        Offered = 5,
        Rejected = 6,
        Withdrawn = 7
    }

    public class CareerOpportunity : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Company { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Requirements { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Location { get; set; } = string.Empty;

        public JobType Type { get; set; } = JobType.FullTime;

        public ExperienceLevel Experience { get; set; } = ExperienceLevel.Entry;

        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }

        public DateTime ApplicationDeadline { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(500)]
        public string CompanyLogo { get; set; } = string.Empty;

        [MaxLength(200)]
        public string ContactEmail { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Skills { get; set; } = string.Empty;

        public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
    }

    public class JobApplication : BaseEntity
    {
        [Required]
        public Guid OpportunityId { get; set; }
        public CareerOpportunity? Opportunity { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;

        [MaxLength(500)]
        public string CoverLetter { get; set; } = string.Empty;

        [MaxLength(500)]
        public string ResumePath { get; set; } = string.Empty;

        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
    }
}