using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    // Authentication ViewModels
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        [Required]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, ErrorMessage = "The password must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // Contact ViewModels
    public class ContactViewModel
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Please enter a valid phone number")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Subject is required")]
        [StringLength(200, ErrorMessage = "Subject cannot be longer than 200 characters")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Message is required")]
        [StringLength(1000, ErrorMessage = "Message cannot be longer than 1000 characters")]
        public string Message { get; set; } = string.Empty;

        public string? InquiryType { get; set; }
        public string? PreferredContactMethod { get; set; }
    }

    // Feedback ViewModels
    public class FeedbackViewModel
    {
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Feedback type is required")]
        public string FeedbackType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Rating is required")]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Message is required")]
        [StringLength(1000, ErrorMessage = "Message cannot be longer than 1000 characters")]
        public string Message { get; set; } = string.Empty;

        public string? Department { get; set; }
        public bool IsAnonymous { get; set; }
        public bool AllowContact { get; set; }
    }

    // Error ViewModels - moved to separate namespace to avoid conflicts

    // Dashboard ViewModels
    public class StudentDashboardViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public decimal CGPA { get; set; }
        public int TotalCredits { get; set; }
        public List<AnnouncementViewModel> RecentAnnouncements { get; set; } = new();
        public List<AssignmentViewModel> PendingAssignments { get; set; } = new();
        public List<UpcomingClassViewModel> UpcomingClasses { get; set; } = new();
        public List<PaymentDueViewModel> PaymentsDue { get; set; } = new();
    }

    public class AnnouncementViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime DatePosted { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public bool IsImportant { get; set; }
    }

    public class AssignmentViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int MaxMarks { get; set; }
    }

    public class UpcomingClassViewModel
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Teacher { get; set; } = string.Empty;
        public DateTime DateTime { get; set; }
        public string Room { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Lecture, Lab, Tutorial
    }

    public class PaymentDueViewModel
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    // Course ViewModels
    public class CourseDetailViewModel
    {
        public Course Course { get; set; } = new();
        public List<Subject> Subjects { get; set; } = new();
        public List<Faculty> Faculty { get; set; } = new();
        public List<Admission> EnrolledStudents { get; set; } = new();
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public bool IsEnrollmentOpen { get; set; }
    }

    // Admin ViewModels
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalFaculty { get; set; }
        public int TotalCourses { get; set; }
        public int PendingAdmissions { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<RecentAdmissionViewModel> RecentAdmissions { get; set; } = new();
        public List<PaymentSummaryViewModel> RecentPayments { get; set; } = new();
        public List<AnnouncementViewModel> RecentAnnouncements { get; set; } = new();
    }

    public class RecentAdmissionViewModel
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public DateTime ApplicationDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class PaymentSummaryViewModel
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    // Search and Filter ViewModels
    public class SearchViewModel
    {
        public string Query { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public List<SearchResultViewModel> Results { get; set; } = new();
        public int TotalResults { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class SearchResultViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public DateTime LastModified { get; set; }
    }

    // Statistics ViewModels
    public class StatisticsViewModel
    {
        public Dictionary<string, int> EnrollmentByDepartment { get; set; } = new();
        public Dictionary<string, decimal> RevenueByMonth { get; set; } = new();
        public Dictionary<string, int> AdmissionsByStatus { get; set; } = new();
        public Dictionary<string, int> StudentsByYear { get; set; } = new();
    }

    public class StudentWithDataViewModel
    {
        public User Student { get; set; } = null!;
        public Admission? Admission { get; set; }
        public decimal TotalPayments { get; set; }
        public Payment? LastPayment { get; set; }
    }
}
