using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum AssignmentStatus
    {
        Pending = 1,
        Submitted = 2,
        Graded = 3,
        Overdue = 4
    }

    public enum AssignmentType
    {
        Programming = 1,
        Report = 2,
        Project = 3,
        Essay = 4,
        Lab = 5,
        Quiz = 6
    }

    public class Assignment : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [MaxLength(2000)]
        public string? Instructions { get; set; }

        public AssignmentType Type { get; set; } = AssignmentType.Programming;

        public int MaxPoints { get; set; } = 100;

        [Required]
        public DateTime DueDate { get; set; }

        public DateTime? StartDate { get; set; }

        public bool AllowLateSubmission { get; set; } = true;

        public int? MaxFileSize { get; set; } = 10; // MB

        [MaxLength(500)]
        public string? SubmissionFormat { get; set; }

        public AssignmentStatus Status { get; set; } = AssignmentStatus.Pending;

        [MaxLength(500)]
        public string? AttachmentPath { get; set; }

        [Required]
        public Guid SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        public Guid FacultyId { get; set; }
        public Faculty? Faculty { get; set; }

        public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
    }

    public class AssignmentSubmission : BaseEntity
    {
        [Required]
        public Guid AssignmentId { get; set; }
        public Assignment? Assignment { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        [Required]
        public DateTime SubmissionDate { get; set; }

        [MaxLength(1000)]
        public string? Comments { get; set; }

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string OriginalFileName { get; set; } = string.Empty;

        public long FileSize { get; set; }

        public bool IsLate { get; set; }

        public int? Grade { get; set; }

        [MaxLength(1000)]
        public string? Feedback { get; set; }

        public DateTime? GradedDate { get; set; }

        public Guid? GradedByFacultyId { get; set; }
        public Faculty? GradedByFaculty { get; set; }

        public AssignmentStatus Status { get; set; } = AssignmentStatus.Submitted;
    }
}