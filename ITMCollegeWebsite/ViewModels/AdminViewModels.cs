using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.ViewModels
{
    public class AdminProfileViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? PhoneNumber { get; set; }

        public DateTime CreatedDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class AdminSettingsViewModel
    {
        [Display(Name = "Email Notifications")]
        public bool EmailNotifications { get; set; } = true;

        [Display(Name = "SMS Notifications")]
        public bool SmsNotifications { get; set; } = false;

        [Display(Name = "Dashboard Refresh Interval (seconds)")]
        [Range(10, 300)]
        public int RefreshInterval { get; set; } = 30;

        [Display(Name = "Default Page Size")]
        [Range(10, 100)]
        public int DefaultPageSize { get; set; } = 20;

        [Display(Name = "Theme")]
        public string Theme { get; set; } = "light";

        [Display(Name = "Language")]
        public string Language { get; set; } = "en";
    }
}