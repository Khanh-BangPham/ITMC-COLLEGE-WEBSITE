using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum MessageStatus
    {
        Draft = 1,
        Sent = 2,
        Delivered = 3,
        Read = 4,
        Archived = 5,
        Deleted = 6
    }

    public enum MessagePriority
    {
        Low = 1,
        Normal = 2,
        High = 3,
        Urgent = 4
    }

    public class Message : BaseEntity
    {
        [Required]
        public string SenderId { get; set; } = string.Empty;
        public User? Sender { get; set; }

        [Required]
        public string RecipientId { get; set; } = string.Empty;
        public User? Recipient { get; set; }

        [Required]
        [MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(5000)]
        public string Body { get; set; } = string.Empty;

        [Required]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public MessageStatus Status { get; set; } = MessageStatus.Sent;

        public MessagePriority Priority { get; set; } = MessagePriority.Normal;

        public bool IsRead { get; set; } = false;

        public DateTime? ReadAtUtc { get; set; }

        public bool SenderDeleted { get; set; } = false;

        public bool RecipientDeleted { get; set; } = false;

        public bool SenderArchived { get; set; } = false;

        public bool RecipientArchived { get; set; } = false;

        public Guid? ParentMessageId { get; set; }
        public Message? ParentMessage { get; set; }

        public ICollection<Message> Replies { get; set; } = new List<Message>();
        public ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
    }

    public class MessageAttachment : BaseEntity
    {
        [Required]
        public Guid MessageId { get; set; }
        public Message? Message { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public long FileSize { get; set; }
    }

    public class MessageThread : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public string InitiatorId { get; set; } = string.Empty;
        public User? Initiator { get; set; }

        public DateTime LastMessageAtUtc { get; set; }

        public ICollection<MessageThreadParticipant> Participants { get; set; } = new List<MessageThreadParticipant>();
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }

    public class MessageThreadParticipant : BaseEntity
    {
        [Required]
        public Guid ThreadId { get; set; }
        public MessageThread? Thread { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public DateTime JoinedAtUtc { get; set; }

        public DateTime? LastReadAtUtc { get; set; }

        public bool IsActive { get; set; } = true;
    }

    // View Models for messaging
    public class MessageListViewModel
    {
        public List<MessageSummaryViewModel> Messages { get; set; } = new();
        public int UnreadCount { get; set; }
        public int TotalCount { get; set; }
        public string Filter { get; set; } = "inbox";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class MessageSummaryViewModel
    {
        public Guid Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public string RecipientEmail { get; set; } = string.Empty;
        public DateTime SentDate { get; set; }
        public bool IsRead { get; set; }
        public MessagePriority Priority { get; set; }
        public string Preview { get; set; } = string.Empty;
        public bool HasAttachments { get; set; }
        public int ReplyCount { get; set; }
    }

    public class MessageDetailViewModel
    {
        public Message Message { get; set; } = new();
        public List<Message> Thread { get; set; } = new();
        public bool CanReply { get; set; } = true;
        public bool CanDelete { get; set; } = true;
        public bool CanArchive { get; set; } = true;
    }

    public class ComposeMessageViewModel
    {
        [Required]
        public string RecipientId { get; set; } = string.Empty;

        public string RecipientName { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(5000)]
        public string Body { get; set; } = string.Empty;

        public MessagePriority Priority { get; set; } = MessagePriority.Normal;

        public Guid? ParentMessageId { get; set; }

        public List<IFormFile> Attachments { get; set; } = new();

        public List<User> AvailableRecipients { get; set; } = new();
    }
}