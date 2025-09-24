using System.ComponentModel.DataAnnotations;
using ITMCollegeWebsite.Models;

namespace ITMCollegeWebsite.ViewModels
{
    public class CreateAdmissionViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [StringLength(500, ErrorMessage = "Address cannot be longer than 500 characters")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Course is required")]
        public int CourseId { get; set; }

        public string? ParentName { get; set; }
        public string? ParentPhone { get; set; }
        public string? PreviousEducation { get; set; }
        public IFormFile? PhotoFile { get; set; }
        public List<Course> AvailableCourses { get; set; } = new();
    }

    public class EditAdmissionViewModel
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [StringLength(500, ErrorMessage = "Address cannot be longer than 500 characters")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Course is required")]
        public int CourseId { get; set; }

        public string? ParentName { get; set; }
        public string? ParentPhone { get; set; }
        public string? PreviousEducation { get; set; }
        public string? PhotoPath { get; set; }
        public IFormFile? PhotoFile { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewedBy { get; set; }
        public List<Course> AvailableCourses { get; set; } = new();
    }

    public class AdmissionDetailsViewModel
    {
        public Admission Admission { get; set; } = new();
        public Course Course { get; set; } = new();
        public List<ITMCollegeWebsite.Models.PaymentDueViewModel> PaymentHistory { get; set; } = new();
        
        // Properties for direct access
        public Guid Id => Admission.Id;
        public string StudentId => Admission.StudentId ?? string.Empty;
        public string FirstName => Admission.FirstName ?? string.Empty;
        public string LastName => Admission.LastName ?? string.Empty;
        public string Email => Admission.Email ?? string.Empty;
        public string Phone => Admission.Phone ?? string.Empty;
        public DateTime DateOfBirth => DateTime.Now; // Placeholder as not in model
        public string Address => string.Empty; // Placeholder as not in model
        public string Gender => string.Empty; // Placeholder as not in model
        public DateTime CreatedAt => Admission.CreatedAtUtc;
        public string CourseName => Course.Name ?? string.Empty;
        public string PreviousEducation => Admission.PreviousEducation ?? string.Empty;
        public string PreviousGrade => string.Empty; // Placeholder as not in model
        public string PreviousInstitution => string.Empty; // Placeholder as not in model
        public bool HasSportsInterest => Admission.PlaysSports;
        public string SportsDetails => string.Empty; // Placeholder as not in model
        public string AdditionalNotes => string.Empty; // Placeholder as not in model
        public string AdminNotes => Admission.AdminNote ?? string.Empty;
        public DateTime? ReviewedAt => null; // Placeholder as not in model
        public string ReviewedBy => string.Empty; // Placeholder as not in model
        public AdmissionStatus Status => Admission.Status;
        public bool IsPaymentCompleted => false; // Placeholder as not in model
        public DateTime? PaymentDate => null; // Placeholder as not in model
    }
}
