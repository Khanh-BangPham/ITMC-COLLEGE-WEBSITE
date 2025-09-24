using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public class Department : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1024)]
        public string? Description { get; set; }

        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<Faculty> Faculties { get; set; } = new List<Faculty>();
    }

    public class Course : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string Code { get; set; } = string.Empty; // e.g. BSc-CS

        [Required]
        [MaxLength(128)]
        public string Name { get; set; } = string.Empty;

        public int DurationMonths { get; set; }
        public decimal Fee { get; set; }
        
        [MaxLength(1024)]
        public string? Description { get; set; }

        [MaxLength(256)]
        public string? ThumbnailPath { get; set; }

        public bool Featured { get; set; } = false;
        public bool IsActive { get; set; } = true;

        [Required]
        public Guid DepartmentId { get; set; }
        public Department? Department { get; set; }

        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
        public ICollection<ClassSection> Classes { get; set; } = new List<ClassSection>();
    }

    public enum SubjectType
    {
        Core = 1,
        Optional = 2
    }

    public class Subject : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string Name { get; set; } = string.Empty;

        public SubjectType Type { get; set; }
        public int Credits { get; set; } = 3;
        
        [MaxLength(1024)]
        public string? Description { get; set; }
        
        public int Semester { get; set; } = 1;
        
        [MaxLength(128)]
        public string? Prerequisites { get; set; }
        
        public decimal AdditionalFee { get; set; } = 0;
        public bool IsActive { get; set; } = true;

        [Required]
        public Guid CourseId { get; set; }
        public Course? Course { get; set; }
        
        public Guid? FacultyId { get; set; }
        public Faculty? Faculty { get; set; }
    }

    public class Faculty : BaseEntity
    {
        [Required]
        [MaxLength(128)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public Guid DepartmentId { get; set; }
        public Department? Department { get; set; }

        [MaxLength(128)]
        public string? Email { get; set; }

        [MaxLength(128)]
        public string? Title { get; set; }

        [MaxLength(128)]
        public string? Name { get; set; }

        [MaxLength(1024)]
        public string? Bio { get; set; }

        [MaxLength(512)]
        public string? Qualifications { get; set; }

        [MaxLength(24)]
        public string? Phone { get; set; }

        [MaxLength(256)]
        public string? PhotoPath { get; set; }

        [MaxLength(256)]
        public string? LinkedInUrl { get; set; }

        [MaxLength(256)]
        public string? TwitterUrl { get; set; }

        [MaxLength(256)]
        public string? PersonalWebsite { get; set; }
    }

    public class ClassSection : BaseEntity
    {
        [Required]
        public Guid CourseId { get; set; }
        public Course? Course { get; set; }

        [Required]
        [MaxLength(16)]
        public string Section { get; set; } = "1A"; // e.g., 1A, 1B

        public int Capacity { get; set; } = 50;

        public Guid? TeacherId { get; set; }
        public Faculty? Teacher { get; set; }

        public ICollection<TimetableEntry> Timetable { get; set; } = new List<TimetableEntry>();
    }

    public enum DayOfWeekShort
    {
        Mon = 1, Tue = 2, Wed = 3, Thu = 4, Fri = 5, Sat = 6, Sun = 7
    }

    public class TimetableEntry : BaseEntity
    {
        [Required]
        public Guid ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        public DayOfWeekShort Day { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        
        [MaxLength(64)]
        public string StartTime { get; set; } = "09:00"; // simple HH:mm representation
        [MaxLength(64)]
        public string EndTime { get; set; } = "11:00";

        [MaxLength(64)]
        public string? Room { get; set; }
        [MaxLength(64)]
        public string? SubjectCode { get; set; }
        
        public Guid? SubjectId { get; set; }
        public Subject? Subject { get; set; }
    }
}


