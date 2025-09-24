using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ITMCollegeWebsite.Models
{
    public class Report
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [StringLength(500)]
        public string? Description { get; set; }
        
        public int CategoryId { get; set; }
        public ReportCategory Category { get; set; } = null!;
        
        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Draft"; // Draft, Processing, Ready, Error
        
        [Required]
        [StringLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime? CompletedAt { get; set; }
        
        [StringLength(500)]
        public string? FilePath { get; set; }
        
        [StringLength(50)]
        public string? FileFormat { get; set; } // PDF, Excel, CSV
        
        public long? FileSize { get; set; }
        
        [StringLength(1000)]
        public string? Parameters { get; set; } // JSON string for report parameters
        
        [StringLength(500)]
        public string? ErrorMessage { get; set; }
        
        public bool IsDeleted { get; set; } = false;
    }

    public class ReportCategory
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(200)]
        public string? Description { get; set; }
        
        [StringLength(50)]
        public string BadgeClass { get; set; } = "bg-primary"; // Bootstrap badge class
        
        [StringLength(50)]
        public string IconClass { get; set; } = "fas fa-chart-bar"; // FontAwesome icon class
        
        public bool IsActive { get; set; } = true;
        
        public int SortOrder { get; set; } = 0;
        
        public ICollection<Report> Reports { get; set; } = new List<Report>();
    }

    public class ReportTemplate
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(500)]
        public string? Description { get; set; }
        
        public int CategoryId { get; set; }
        public ReportCategory Category { get; set; } = null!;
        
        [Required]
        public string TemplateDefinition { get; set; } = string.Empty; // JSON string
        
        [Required]
        [StringLength(100)]
        public string QueryName { get; set; } = string.Empty; // Stored procedure or query name
        
        [StringLength(1000)]
        public string? Parameters { get; set; } // JSON string for default parameters
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        [Required]
        [StringLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class ReportSchedule
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
        
        public int TemplateId { get; set; }
        public ReportTemplate Template { get; set; } = null!;
        
        [Required]
        [StringLength(50)]
        public string Frequency { get; set; } = "Daily"; // Daily, Weekly, Monthly, Quarterly
        
        [StringLength(100)]
        public string? CronExpression { get; set; }
        
        [StringLength(1000)]
        public string? Parameters { get; set; } // JSON string
        
        [StringLength(500)]
        public string? EmailRecipients { get; set; } // Comma-separated emails
        
        public bool IsActive { get; set; } = true;
        
        public DateTime? LastRunAt { get; set; }
        
        public DateTime? NextRunAt { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        [Required]
        [StringLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
    }
}
