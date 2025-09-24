using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.ViewModels
{
    public class StudentProfileViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string YearOfStudy { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public string? EmergencyContact { get; set; }
        public string? BloodGroup { get; set; }
        public decimal CGPA { get; set; }
        public int TotalCredits { get; set; }
        
        // Additional properties needed by views
        public string FullName => $"{FirstName} {LastName}";
        public string PhoneNumber => Phone ?? string.Empty;
        public string Course => CourseName;
        public string Semester => YearOfStudy;
        public string CurrentSemester => YearOfStudy;
        public string PhotoPath => ProfilePicture ?? string.Empty;
        public IFormFile? PhotoFile { get; set; }
        public string? ParentName { get; set; }
        public string? ParentPhone { get; set; }
        public string? GuardianName { get; set; }
        public string? PreviousEducation { get; set; }
        public string? PreviousInstitution { get; set; }
        public string? PreviousGrade { get; set; }
        public int PreviousCompletionYear { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime AdmissionDate { get; set; }
        public decimal AttendanceRate { get; set; }
        public int CompletedSubjects { get; set; }
        public int PendingAssignments { get; set; }
    }
}
