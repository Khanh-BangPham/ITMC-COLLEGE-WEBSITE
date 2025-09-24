using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum AnnouncementCategory
    {
        Academic = 1,
        Administrative = 2,
        Events = 3,
        Emergency = 4,
        General = 5,
        Technical = 6
    }

    public enum AnnouncementPriority
    {
        Low = 1,
        Normal = 2,
        High = 3,
        Urgent = 4
    }

    public class Announcement : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public AnnouncementCategory Category { get; set; } = AnnouncementCategory.General;

        public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Normal;

        [Required]
        public string PostedById { get; set; } = string.Empty;
        public User? PostedBy { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsSticky { get; set; } = false;

        [MaxLength(500)]
        public string? AttachmentPath { get; set; }

        [MaxLength(200)]
        public string? ImagePath { get; set; }

        public ICollection<AnnouncementRead> ReadByUsers { get; set; } = new List<AnnouncementRead>();
    }

    public class AnnouncementRead : BaseEntity
    {
        [Required]
        public Guid AnnouncementId { get; set; }
        public Announcement? Announcement { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public DateTime ReadAt { get; set; }
    }

    public class AnnouncementSubscription : BaseEntity
    {
        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public AnnouncementCategory Category { get; set; }

        public bool IsActive { get; set; } = true;

        public bool EmailNotification { get; set; } = true;

        public bool PushNotification { get; set; } = false;
    }
}