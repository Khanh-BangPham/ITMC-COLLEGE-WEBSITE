using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum GradeStatus
    {
        Pending = 1,
        Graded = 2,
        Published = 3
    }

    public enum AttendanceStatus
    {
        Present = 1,
        Absent = 2,
        Late = 3,
        Excused = 4
    }

    public class Grade : BaseEntity
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        [Required]
        public Guid SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        public Guid AssignmentId { get; set; }
        public Assignment? Assignment { get; set; }

        [Required]
        [MaxLength(10)]
        public string GradeValue { get; set; } = string.Empty; // A, B+, B, etc.

        public decimal? NumericGrade { get; set; }

        public int MaxPoints { get; set; } = 100;

        public int PointsEarned { get; set; }

        [MaxLength(1000)]
        public string? Comments { get; set; }

        [Required]
        public Guid GradedByFacultyId { get; set; }
        public Faculty? GradedByFaculty { get; set; }

        public DateTime? GradedDate { get; set; }

        public int Semester { get; set; } = 1;

        public GradeStatus Status { get; set; } = GradeStatus.Pending;

        public bool IsPublished { get; set; } = false;
    }

    public class Attendance : BaseEntity
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;
        public User? Student { get; set; }

        [Required]
        public Guid SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        public DateTime ClassDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;

        [MaxLength(500)]
        public string? Notes { get; set; }

        [Required]
        public Guid MarkedByFacultyId { get; set; }
        public Faculty? MarkedByFaculty { get; set; }

        public DateTime? MarkedAt { get; set; }
    }

    public class AttendanceSummary
    {
        public string StudentId { get; set; } = string.Empty;
        public Guid SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public int TotalClasses { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LateCount { get; set; }
        public int ExcusedCount { get; set; }
        public decimal AttendancePercentage { get; set; }
    }
}
