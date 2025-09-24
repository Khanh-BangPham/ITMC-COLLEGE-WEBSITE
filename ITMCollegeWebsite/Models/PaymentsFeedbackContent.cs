using System;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public enum PaymentStatus
    {
        Pending = 0,
        Completed = 1,
        Failed = 2,
        Refunded = 3,
        Cancelled = 4
    }

    public class Payment : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string PaymentId { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? StudentId { get; set; }

        [MaxLength(64)]
        public string? OrderId { get; set; }

        [MaxLength(64)]
        public string? CaptureId { get; set; }

        public decimal Amount { get; set; }

        [MaxLength(256)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(16)]
        public string Currency { get; set; } = "USD";

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        [MaxLength(64)]
        public string? PaymentMethod { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAtUtc { get; set; }
    }

    public class PayPalTransaction : BaseEntity
    {
        [MaxLength(64)]
        public string? WebhookEventId { get; set; }
        [MaxLength(64)]
        public string? OrderId { get; set; }
        [MaxLength(64)]
        public string? CaptureId { get; set; }
        public string RawPayload { get; set; } = string.Empty;
        public bool SignatureValid { get; set; }
    }

    public class Feedback : BaseEntity
    {
        [MaxLength(128)]
        public string? Name { get; set; }
        [MaxLength(128)]
        public string? Email { get; set; }
        public int Rating { get; set; }
        [MaxLength(2048)]
        public string Message { get; set; } = string.Empty;
        [MaxLength(64)]
        public string? StudentId { get; set; }
    }

    public class FeedbackAnalysis : BaseEntity
    {
        public Guid FeedbackId { get; set; }
        public Feedback? Feedback { get; set; }
        [MaxLength(32)]
        public string Sentiment { get; set; } = "Neutral";
        [MaxLength(1024)]
        public string? Summary { get; set; }
    }


    public class Achievement : BaseEntity
    {
        [MaxLength(128)]
        public string Title { get; set; } = string.Empty;
        [MaxLength(1024)]
        public string? Description { get; set; }
        public DateTime DateUtc { get; set; }
        [MaxLength(256)]
        public string? ImagePath { get; set; }
    }

    public class Facility : BaseEntity
    {
        [MaxLength(128)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(1024)]
        public string? Description { get; set; }
        [MaxLength(256)]
        public string? ImagePath { get; set; }
        [MaxLength(256)]
        public string? Location { get; set; }
    }

    public class MeritListItem : BaseEntity
    {
        [MaxLength(64)]
        public string StudentId { get; set; } = string.Empty;
        [MaxLength(128)]
        public string StudentName { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public int Rank { get; set; }
        public bool Published { get; set; }
    }

    public class EmailTemplate : BaseEntity
    {
        [Required]
        [MaxLength(128)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public string HtmlContent { get; set; } = string.Empty;

        public string? TextContent { get; set; }

        [MaxLength(1024)]
        public string? Description { get; set; }

        public bool UseAI { get; set; } = false;

        [MaxLength(512)]
        public string? AIPromptTemplate { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(64)]
        public string Category { get; set; } = "General";

        [MaxLength(512)]
        public string? Variables { get; set; } // JSON string of available variables
    }

    public class EmailLog : BaseEntity
    {
        [MaxLength(128)]
        public string ToEmail { get; set; } = string.Empty;
        [MaxLength(128)]
        public string Template { get; set; } = string.Empty;
        [MaxLength(64)]
        public string? RelatedStudentId { get; set; }
        public bool Success { get; set; }
        [MaxLength(1024)]
        public string? Error { get; set; }
        public Guid? EmailTemplateId { get; set; }
        public EmailTemplate? EmailTemplate { get; set; }
    }

    public class AdmissionDocument : BaseEntity
    {
        public Guid AdmissionId { get; set; }
        public Admission? Admission { get; set; }

        [Required]
        [MaxLength(64)]
        public string DocumentType { get; set; } = string.Empty; // transcript, identity, photo, certificate, sop

        [Required]
        [MaxLength(512)]
        public string FilePath { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string OriginalFileName { get; set; } = string.Empty;

        public long FileSize { get; set; }

        [MaxLength(64)]
        public string? MimeType { get; set; }

        public bool IsRequired { get; set; }

        public bool IsUploaded { get; set; }

        public bool IsVerified { get; set; }

        [MaxLength(512)]
        public string? VerificationNotes { get; set; }

        public DateTime? VerifiedAt { get; set; }

        [MaxLength(128)]
        public string? VerifiedBy { get; set; }
    }

    public class OtpAttempt : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public string StudentId { get; set; } = string.Empty;

        [Required]
        [MaxLength(45)]
        public string IpAddress { get; set; } = string.Empty;

        public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;

        public bool IsSuccessful { get; set; }

        [MaxLength(256)]
        public string? UserAgent { get; set; }
    }
}


