using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public interface IReportService
    {
        Task<byte[]> GenerateAdmissionsReportPdfAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GenerateAdmissionsReportExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GeneratePaymentsReportPdfAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GeneratePaymentsReportExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GenerateMeritListPdfAsync(string? courseCode = null);
        Task<byte[]> GenerateMeritListExcelAsync(string? courseCode = null);
        Task<byte[]> GenerateEnrolledStudentsReportPdfAsync(string? courseCode = null);
        Task<byte[]> GenerateEnrolledStudentsReportExcelAsync(string? courseCode = null);
        Task<byte[]> GenerateBlankAdmissionFormPdfAsync();
    }
}