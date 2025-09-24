using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public class OtpRateLimitService : IOtpRateLimitService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<OtpRateLimitService> _logger;

        // Rate limiting configuration
        private static readonly int MaxAttemptsPerHour = 5;
        private static readonly int MaxAttemptsPerDay = 20;
        private static readonly TimeSpan CooldownPeriod = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan HourlyWindow = TimeSpan.FromHours(1);
        private static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

        public OtpRateLimitService(AppDbContext db, ILogger<OtpRateLimitService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<bool> CanRequestOtpAsync(string studentId, string ipAddress, string userAgent)
        {
            var now = DateTime.UtcNow;

            // Check hourly limit
            var hourlyAttempts = await _db.OtpAttempts
                .Where(a => a.StudentId == studentId &&
                           a.IpAddress == ipAddress &&
                           a.AttemptedAt >= now.Subtract(HourlyWindow))
                .CountAsync();

            if (hourlyAttempts >= MaxAttemptsPerHour)
            {
                _logger.LogWarning($"OTP rate limit exceeded (hourly) for StudentId: {studentId}, IP: {ipAddress}");
                return false;
            }

            // Check daily limit
            var dailyAttempts = await _db.OtpAttempts
                .Where(a => a.StudentId == studentId &&
                           a.AttemptedAt >= now.Subtract(DailyWindow))
                .CountAsync();

            if (dailyAttempts >= MaxAttemptsPerDay)
            {
                _logger.LogWarning($"OTP rate limit exceeded (daily) for StudentId: {studentId}");
                return false;
            }

            // Check if in cooldown period after recent failed attempts
            var recentFailedAttempts = await _db.OtpAttempts
                .Where(a => a.StudentId == studentId &&
                           a.IpAddress == ipAddress &&
                           !a.IsSuccessful &&
                           a.AttemptedAt >= now.Subtract(CooldownPeriod))
                .CountAsync();

            if (recentFailedAttempts >= 3)
            {
                _logger.LogWarning($"OTP cooldown period active for StudentId: {studentId}, IP: {ipAddress}");
                return false;
            }

            return true;
        }

        public async Task RecordOtpAttemptAsync(string studentId, string ipAddress, string userAgent, bool isSuccessful)
        {
            var attempt = new OtpAttempt
            {
                StudentId = studentId,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                AttemptedAt = DateTime.UtcNow,
                IsSuccessful = isSuccessful
            };

            _db.OtpAttempts.Add(attempt);
            await _db.SaveChangesAsync();

            _logger.LogInformation($"OTP attempt recorded: StudentId: {studentId}, IP: {ipAddress}, Success: {isSuccessful}");
        }

        public async Task<int> GetRemainingAttemptsAsync(string studentId, string ipAddress)
        {
            var now = DateTime.UtcNow;

            var hourlyAttempts = await _db.OtpAttempts
                .Where(a => a.StudentId == studentId &&
                           a.IpAddress == ipAddress &&
                           a.AttemptedAt >= now.Subtract(HourlyWindow))
                .CountAsync();

            return Math.Max(0, MaxAttemptsPerHour - hourlyAttempts);
        }

        public async Task<TimeSpan?> GetCooldownTimeAsync(string studentId, string ipAddress)
        {
            var now = DateTime.UtcNow;

            var recentFailedAttempts = await _db.OtpAttempts
                .Where(a => a.StudentId == studentId &&
                           a.IpAddress == ipAddress &&
                           !a.IsSuccessful &&
                           a.AttemptedAt >= now.Subtract(CooldownPeriod))
                .OrderByDescending(a => a.AttemptedAt)
                .Take(3)
                .ToListAsync();

            if (recentFailedAttempts.Count >= 3)
            {
                var latestFailedAttempt = recentFailedAttempts.First().AttemptedAt;
                var cooldownEnds = latestFailedAttempt.Add(CooldownPeriod);

                if (cooldownEnds > now)
                {
                    return cooldownEnds - now;
                }
            }

            return null;
        }

        // Cleanup old attempts (should be called periodically)
        public async Task CleanupOldAttemptsAsync()
        {
            var cutoffDate = DateTime.UtcNow.Subtract(TimeSpan.FromDays(30));

            var oldAttempts = await _db.OtpAttempts
                .Where(a => a.AttemptedAt < cutoffDate)
                .ToListAsync();

            if (oldAttempts.Any())
            {
                _db.OtpAttempts.RemoveRange(oldAttempts);
                await _db.SaveChangesAsync();

                _logger.LogInformation($"Cleaned up {oldAttempts.Count} old OTP attempts");
            }
        }
    }
}