using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public interface IOtpRateLimitService
    {
        Task<bool> CanRequestOtpAsync(string studentId, string ipAddress, string userAgent);
        Task RecordOtpAttemptAsync(string studentId, string ipAddress, string userAgent, bool isSuccessful);
        Task<int> GetRemainingAttemptsAsync(string studentId, string ipAddress);
        Task<TimeSpan?> GetCooldownTimeAsync(string studentId, string ipAddress);
    }
}