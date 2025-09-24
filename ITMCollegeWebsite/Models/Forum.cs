using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public class ForumCategory : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Icon { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;

        [MaxLength(50)]
        public string Color { get; set; } = string.Empty;

        public ICollection<ForumTopic> Topics { get; set; } = new List<ForumTopic>();
    }

    public class ForumTopic : BaseEntity
    {
        [Required]
        [MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public Guid CategoryId { get; set; }
        public ForumCategory? Category { get; set; }

        [Required]
        public string AuthorId { get; set; } = string.Empty;
        public User? Author { get; set; }

        [Required]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public bool IsSticky { get; set; } = false;

        public bool IsLocked { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public int ViewCount { get; set; } = 0;

        public DateTime LastReplyAt { get; set; } = DateTime.UtcNow;

        [MaxLength(200)]
        public string LastReplyBy { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Tags { get; set; } = string.Empty;

        public ICollection<ForumPost> Posts { get; set; } = new List<ForumPost>();
        public ICollection<ForumSubscription> Subscriptions { get; set; } = new List<ForumSubscription>();
    }

    public class ForumPost : BaseEntity
    {
        [Required]
        public Guid TopicId { get; set; }
        public ForumTopic? Topic { get; set; }

        [Required]
        public string AuthorId { get; set; } = string.Empty;
        public User? Author { get; set; }

        [Required]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int LikeCount { get; set; } = 0;

        public bool IsEdited { get; set; } = false;

        public DateTime? EditedAt { get; set; }

        public Guid? ParentPostId { get; set; }
        public ForumPost? ParentPost { get; set; }

        public ICollection<ForumPost> Replies { get; set; } = new List<ForumPost>();
        public ICollection<ForumLike> Likes { get; set; } = new List<ForumLike>();
        public ICollection<ForumReport> Reports { get; set; } = new List<ForumReport>();
    }

    public class ForumLike : BaseEntity
    {
        [Required]
        public Guid PostId { get; set; }
        public ForumPost? Post { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }
    }

    public class ForumSubscription : BaseEntity
    {
        [Required]
        public Guid TopicId { get; set; }
        public ForumTopic? Topic { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public bool IsActive { get; set; } = true;

        public bool EmailNotifications { get; set; } = true;
    }

    public class ForumReport : BaseEntity
    {
        [Required]
        public Guid PostId { get; set; }
        public ForumPost? Post { get; set; }

        [Required]
        public string ReportedById { get; set; } = string.Empty;
        public User? ReportedBy { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public ReportStatus Status { get; set; } = ReportStatus.Pending;

        public string? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }

        public DateTime? ReviewedAt { get; set; }

        [MaxLength(1000)]
        public string ReviewNotes { get; set; } = string.Empty;
    }

    public enum ReportStatus
    {
        Pending = 1,
        UnderReview = 2,
        Resolved = 3,
        Dismissed = 4
    }
}