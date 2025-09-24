using System.Threading.Tasks;
using System.Collections.Generic;

namespace ITMCollegeWebsite.Services
{
    public interface IEmailService
    {
        Task SendAsync(string toEmail, string subject, string htmlBody);
        Task SendAsync(string toEmail, string subject, string htmlBody, params (string fileName, string contentType, byte[] bytes)[] attachments);
        Task SendTemplatedEmailAsync(string toEmail, string templateName, Dictionary<string, object> variables);
    }

    public interface IFeedbackService
    {
        Task<(string sentiment, string? summary)> AnalyzeAsync(string message);
    }

    public interface IPaymentService
    {
        Task<string> CreateOrderAsync(string studentId, decimal amount, string currency);
        Task HandleWebhookAsync(string rawPayload, IDictionary<string, string> headers);
    }

    public interface IClassAssignmentService
    {
        Task AssignAsync(string studentId, string courseCode);
    }

    public interface IStudentAccountService
    {
        Task CreateOrResetStudentAccountAsync(string studentEmail, string studentId);
    }
}


