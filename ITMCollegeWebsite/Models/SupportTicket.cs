using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum TicketStatus
    {
        Open = 1,
        InProgress = 2,
        Resolved = 3,
        Closed = 4
    }

    public enum TicketPriority
    {
        Low = 1,
        Medium = 2,
        High = 3,
        Urgent = 4
    }

    public enum TicketCategory
    {
        Technical = 1,
        Academic = 2,
        Account = 3,
        Financial = 4,
        Registration = 5,
        Other = 6
    }

    public class SupportTicket : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        public TicketCategory Category { get; set; } = TicketCategory.Other;

        public TicketPriority Priority { get; set; } = TicketPriority.Medium;

        public TicketStatus Status { get; set; } = TicketStatus.Open;

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public string? AssignedToId { get; set; }
        public User? AssignedTo { get; set; }

        public DateTime? ResolvedAtUtc { get; set; }

        public ICollection<SupportTicketComment> Comments { get; set; } = new List<SupportTicketComment>();
    }

    public class SupportTicketComment : BaseEntity
    {
        [Required]
        public Guid TicketId { get; set; }
        public SupportTicket? Ticket { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;

        public bool IsStaffReply { get; set; } = false;
    }
}