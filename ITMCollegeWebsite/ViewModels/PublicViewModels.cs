using System.ComponentModel.DataAnnotations;
using ITMCollegeWebsite.Models;

namespace ITMCollegeWebsite.ViewModels
{
    public class SubjectSelectionViewModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public string AcademicYear { get; set; } = string.Empty;
        public List<SubjectGroupViewModel> SubjectGroups { get; set; } = new();
        public List<Subject> CoreSubjects { get; set; } = new();
        public List<Subject> ElectiveSubjects { get; set; } = new();
        public List<Subject> OptionalSubjects { get; set; } = new();
        public List<int> SelectedSubjectIds { get; set; } = new();
        public int MinCredits { get; set; }
        public int MaxCredits { get; set; }
        public int SelectedCredits { get; set; }
        public int MinElectives { get; set; }
        public int MaxElectives { get; set; }
        public DateTime SelectionDeadline { get; set; }
    }

    public class SubjectGroupViewModel
    {
        public string GroupName { get; set; } = string.Empty;
        public string GroupType { get; set; } = string.Empty; // Core, Elective, Lab
        public List<Subject> Subjects { get; set; } = new();
        public int MinSubjects { get; set; }
        public int MaxSubjects { get; set; }
        public bool IsRequired { get; set; }
    }

    public class CourseDetailsViewModel
    {
        public Course Course { get; set; } = new();
        public List<Subject> CoreSubjects { get; set; } = new();
        public List<Subject> ElectiveSubjects { get; set; } = new();
        public List<Faculty> Faculty { get; set; } = new();
        public List<Achievement> Achievements { get; set; } = new();
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public bool IsEnrollmentOpen { get; set; }
        public List<string> CareerOpportunities { get; set; } = new();
        public List<string> Prerequisites { get; set; } = new();
    }

    public class FacultiesListViewModel
    {
        public List<Faculty> Faculty { get; set; } = new();
        public List<string> Departments { get; set; } = new();
        public string SelectedDepartment { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;
        public int TotalCount { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }

    public class FacilitiesListViewModel
    {
        public List<Facility> Facilities { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public string SelectedCategory { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;
        public int TotalCount { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }

    public class EventsListViewModel
    {
        public List<EventItem> UpcomingEvents { get; set; } = new();
        public List<EventItem> PastEvents { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public string SelectedCategory { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;
    }
}
