using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum EventType
    {
        Academic = 1,
        Social = 2,
        Sports = 3,
        Cultural = 4,
        Technical = 5,
        Workshop = 6,
        Seminar = 7,
        Conference = 8
    }

    public enum EventStatus
    {
        Scheduled = 1,
        Ongoing = 2,
        Completed = 3,
        Cancelled = 4,
        Postponed = 5
    }

    public class EventItem : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        public DateTime EventDate { get; set; }

        // Legacy property for backward compatibility
        public DateTime EventDateUtc 
        { 
            get => EventDate; 
            set => EventDate = value; 
        }

        public DateTime? EndDate { get; set; }

        [MaxLength(128)]
        public string? Location { get; set; }

        [MaxLength(128)]
        public string? Venue { get; set; }

        public EventType Type { get; set; } = EventType.Academic;

        // Legacy property for backward compatibility
        public string EventTypeString 
        { 
            get => Type.ToString(); 
            set 
            { 
                if (Enum.TryParse<EventType>(value, out var result))
                    Type = result;
            } 
        }

        public EventStatus Status { get; set; } = EventStatus.Scheduled;

        public bool IsActive { get; set; } = true;

        public bool IsPublic { get; set; } = true;

        public int? MaxParticipants { get; set; }

        public int? CurrentParticipants { get; set; }

        [MaxLength(256)]
        public string? ImagePath { get; set; }

        // Legacy property for backward compatibility
        public string? ThumbnailPath 
        { 
            get => ImagePath; 
            set => ImagePath = value; 
        }

        [MaxLength(500)]
        public string? RegistrationUrl { get; set; }

        [MaxLength(500)]
        public string? ContactEmail { get; set; }

        [MaxLength(24)]
        public string? ContactPhone { get; set; }

        [MaxLength(128)]
        public string? OrganizerName { get; set; }

        public decimal? Fee { get; set; }

        public bool RequiresRegistration { get; set; } = false;

        public DateTime? RegistrationDeadline { get; set; }

        [MaxLength(1000)]
        public string? AdditionalInfo { get; set; }

        // Relationships
        [Required]
        public string CreatedById { get; set; } = string.Empty;
        public User CreatedBy { get; set; } = null!;

        public string? UpdatedById { get; set; }
        public User? UpdatedBy { get; set; }

        public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
        public ICollection<EventAttachment> Attachments { get; set; } = new List<EventAttachment>();
    }

    public class EventRegistration : BaseEntity
    {
        [Required]
        public Guid EventId { get; set; }
        public EventItem? Event { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        [Required]
        public DateTime RegistrationDate { get; set; }

        public bool IsConfirmed { get; set; } = false;

        public DateTime? ConfirmationDate { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public bool IsAttended { get; set; } = false;

        public DateTime? AttendanceDate { get; set; }
    }

    public class EventAttachment : BaseEntity
    {
        [Required]
        public Guid EventId { get; set; }
        public EventItem? Event { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public long FileSize { get; set; }

        [MaxLength(200)]
        public string? Description { get; set; }

        // Foreign Keys
        public string? UploadedById { get; set; }

        // Navigation Properties
        public User? UploadedBy { get; set; }
    }
}
