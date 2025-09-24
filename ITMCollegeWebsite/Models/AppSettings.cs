using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Models
{
    public class ContactSettings
    {
        public string Address { get; set; } = "590 Cach Mang Thang Tam, Ward 11, District 3, Ho Chi Minh City, Vietnam";
        public string Phone { get; set; } = "+84 28 3930 0660";
        public string Email { get; set; } = "info@itm.edu.vn";
        public string Website { get; set; } = "https://itm.edu.vn";
    }

    public class SocialMediaSettings
    {
        public string Facebook { get; set; } = "https://www.facebook.com/itmcollege";
        public string Twitter { get; set; } = "https://twitter.com/itmcollege";
        public string LinkedIn { get; set; } = "https://linkedin.com/school/itm-college";
        public string Instagram { get; set; } = "https://instagram.com/itmcollege";
        public string YouTube { get; set; } = "https://youtube.com/@itmcollege";
    }

    public class LegalPagesSettings
    {
        public string PrivacyPolicy { get; set; } = "/Legal/Privacy";
        public string TermsOfUse { get; set; } = "/Legal/Terms";
        public string Accessibility { get; set; } = "/Legal/Accessibility";
    }

    public class StudentServicesSettings
    {
        public string AcademicCalendar { get; set; } = "/Student/Calendar";
        public string StudentHandbook { get; set; } = "/Student/Handbook";
        public string CareerServices { get; set; } = "/Student/Career";
        public string LibraryResources { get; set; } = "/Student/Library";
        public string ITSupport { get; set; } = "/Student/Support";
    }

    public class AppSettings
    {
        public ContactSettings Contact { get; set; } = new();
        public SocialMediaSettings SocialMedia { get; set; } = new();
        public LegalPagesSettings LegalPages { get; set; } = new();
        public StudentServicesSettings StudentServices { get; set; } = new();
    }
}