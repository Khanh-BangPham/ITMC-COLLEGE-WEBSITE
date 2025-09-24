using System.ComponentModel.DataAnnotations;
using ITMCollegeWebsite.Models;

namespace ITMCollegeWebsite.ViewModels
{
    public class StudentAssignmentsViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public List<AssignmentViewModel> PendingAssignments { get; set; } = new();
        public List<AssignmentViewModel> CompletedAssignments { get; set; } = new();
        public List<AssignmentViewModel> OverdueAssignments { get; set; } = new();
        public List<AssignmentViewModel> Assignments { get; set; } = new();
        
        // Count properties
        public int PendingCount => PendingAssignments.Count;
        public int SubmittedCount => CompletedAssignments.Count;
        public int GradedCount => CompletedAssignments.Count(a => !string.IsNullOrEmpty(a.Status) && a.Status != "Submitted");
        public int OverdueCount => OverdueAssignments.Count;
    }

    public class StudentResultsViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public decimal CGPA { get; set; }
        public List<SubjectResultViewModel> SubjectResults { get; set; } = new();
        public List<SemesterResultViewModel> SemesterResults { get; set; } = new();
    }

    public class SubjectResultViewModel
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string Grade { get; set; } = string.Empty;
        public decimal Marks { get; set; }
        public decimal MaxMarks { get; set; }
        public int Credits { get; set; }
    }

    public class SemesterResultViewModel
    {
        public string Semester { get; set; } = string.Empty;
        public decimal SGPA { get; set; }
        public int TotalCredits { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class StudentTimetableViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public string CurrentSemester { get; set; } = string.Empty;
        public List<TimetableSlotViewModel> MondaySlots { get; set; } = new();
        public List<TimetableSlotViewModel> TuesdaySlots { get; set; } = new();
        public List<TimetableSlotViewModel> WednesdaySlots { get; set; } = new();
        public List<TimetableSlotViewModel> ThursdaySlots { get; set; } = new();
        public List<TimetableSlotViewModel> FridaySlots { get; set; } = new();
        public List<TimetableSlotViewModel> SaturdaySlots { get; set; } = new();
    }

    public class TimetableSlotViewModel
    {
        public string Time { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Teacher { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Lecture, Lab, Tutorial
    }

    public class AssignmentViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string AssignedBy { get; set; } = string.Empty;
        public string? Grade { get; set; }
        public bool IsOverdue { get; set; }
        public string? AttachmentUrl { get; set; }
    }

    public class StudentCourseViewModel
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Duration { get; set; }
        public decimal Fee { get; set; }
        public string Semester { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Enrolled, Completed, In Progress
        public DateTime EnrollmentDate { get; set; }
        public List<SubjectViewModel> Subjects { get; set; } = new();
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; }
        
        // Additional properties for view
        public int EnrolledSubjects => Subjects.Count;
        public int CompletedSubjects => Subjects.Count(s => s.Status == "Completed");
        public int TotalSubjects => Subjects.Count;
        public decimal Progress => TotalSubjects > 0 ? (decimal)CompletedSubjects / TotalSubjects * 100 : 0;
    }

    public class SubjectViewModel
    {
        public int SubjectId { get; set; }
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Type { get; set; } = string.Empty; // Core, Optional, Elective
        public string TeacherName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Completed, In Progress, Not Started
        public decimal? Grade { get; set; }
    }
}
