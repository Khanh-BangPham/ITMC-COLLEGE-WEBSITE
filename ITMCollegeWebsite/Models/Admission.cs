using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum AdmissionStatus
    {
        Pending = 0,
        Waiting = 1,
        Accepted = 2,
        Rejected = 3,
        NeedInfo = 4,
        Enrolled = 5
    }

    public class Admission : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string StudentId { get; set; } = string.Empty; // generated unique

        [Required]
        [MaxLength(128)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(24)]
        public string? Phone { get; set; }

        [MaxLength(128)]
        public string CourseCode { get; set; } = string.Empty;

        public string? PreviousEducation { get; set; }

        public bool PlaysSports { get; set; }

        public string? DocumentsFolder { get; set; }

        public AdmissionStatus Status { get; set; } = AdmissionStatus.Waiting;

        [MaxLength(256)]
        public string? AdminNote { get; set; }

        [MaxLength(256)]
        public string? NeedInfoNote { get; set; }

        [MaxLength(256)]
        public string? RejectionNote { get; set; }

        [MaxLength(256)]
        public string? AcceptanceNote { get; set; }

        // OTP for status check
        [MaxLength(256)]
        public string? OtpHash { get; set; }
        public DateTime? OtpExpiryUtc { get; set; }

        [MaxLength(256)]
        public string? PhotoPath { get; set; }

        // Merit score calculation
        public decimal MeritScore { get; set; }

        // Application date
        public DateTime ApplicationDate { get; set; } = DateTime.UtcNow;

        // Score for evaluation
        public decimal? Score { get; set; }

        // User relationship
        public string? UserId { get; set; }
        public User? User { get; set; }

        // Course relationship
        public Guid? CourseId { get; set; }
        public Course? Course { get; set; }

        // Session relationship
        public int? SessionId { get; set; }
        public Session? Session { get; set; }

        // Emergency contact information
        [MaxLength(128)]
        public string? EmergencyContactName { get; set; }

        [MaxLength(24)]
        public string? EmergencyContactPhone { get; set; }

        [MaxLength(64)]
        public string? EmergencyContactRelation { get; set; }

        // Selected subjects after acceptance
        public ICollection<AdmissionSubject> SelectedSubjects { get; set; } = new List<AdmissionSubject>();
    }

    public class AdmissionSubject : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string StudentId { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string SubjectCode { get; set; } = string.Empty;

        [Required]
        public Guid SubjectId { get; set; }
        public Subject? Subject { get; set; }
    }
}


