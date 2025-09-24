using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace ITMCollegeWebsite.Models
{
    public enum UserRole
    {
        Admin = 1,
        Student = 2
    }

    public class User : IdentityUser
    {
        [Required]
        public UserRole Role { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(64)]
        public string? StudentId { get; set; }

        [Required]
        [MaxLength(128)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAtUtc { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public DateTime? LastLoginAtUtc { get; set; }

        // Legacy property for backward compatibility
        public DateTime? LastLoginAt 
        { 
            get => LastLoginAtUtc; 
            set => LastLoginAtUtc = value; 
        }
    }
}


