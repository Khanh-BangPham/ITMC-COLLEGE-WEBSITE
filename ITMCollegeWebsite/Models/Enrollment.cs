using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum EnrollmentStatus
    {
        Enrolled = 1,
        Completed = 2,
        Dropped = 3,
        Suspended = 4
    }

    public class Enrollment : BaseEntity
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        [Required]
        public Guid CourseId { get; set; }
        public Course? Course { get; set; }

        [Required]
        public Guid ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;
        public DateTime? CompletionDate { get; set; }
        
        public int Semester { get; set; } = 1;
        
        public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Enrolled;
        
        [MaxLength(1000)]
        public string? Notes { get; set; }
        
        public decimal? FinalGrade { get; set; }
        public string? FinalGradeLetter { get; set; }
        
        public bool IsActive { get; set; } = true;
    }
}
