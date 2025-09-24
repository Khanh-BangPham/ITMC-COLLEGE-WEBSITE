using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using MimeKit.Utils;

namespace ITMCollegeWebsite.Services
{
    public class EmailService : IEmailService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;
        private readonly IEmailTemplateService _templateService;

        public EmailService(AppDbContext db, IConfiguration config, ILogger<EmailService> logger, IEmailTemplateService templateService)
        {
            _db = db; _config = config; _logger = logger; _templateService = templateService;
        }
        public async Task SendAsync(string toEmail, string subject, string htmlBody)
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(_config["Smtp:From"] ?? "noreply@itmcollege.edu"));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            try
            {
                using var client = new SmtpClient();
                var host = _config["Smtp:Host"] ?? "smtp.example.com";
                var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
                await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
                var user = _config["Smtp:User"];
                var pass = _config["Smtp:Pass"];
                if (!string.IsNullOrWhiteSpace(user))
                    await client.AuthenticateAsync(user, pass);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                _db.EmailLogs.Add(new EmailLog { ToEmail = toEmail, Template = subject, Success = true });
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email");
                _db.EmailLogs.Add(new EmailLog { ToEmail = toEmail, Template = subject, Success = false, Error = ex.Message });
                await _db.SaveChangesAsync();
            }
        }

        public async Task SendAsync(string toEmail, string subject, string htmlBody, params (string fileName, string contentType, byte[] bytes)[] attachments)
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(_config["Smtp:From"] ?? "noreply@itmcollege.edu"));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            var builder = new BodyBuilder { HtmlBody = htmlBody };
            foreach (var (fileName, contentType, bytes) in attachments)
            {
                var ct = MimeKit.ContentType.Parse(contentType);
                var attachment = builder.Attachments.Add(fileName, bytes, ct);
                if (attachment is MimePart part)
                {
                    part.ContentId = MimeUtils.GenerateMessageId();
                }
            }
            message.Body = builder.ToMessageBody();
            try
            {
                using var client = new SmtpClient();
                var host = _config["Smtp:Host"] ?? "smtp.example.com";
                var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
                await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
                var user = _config["Smtp:User"];
                var pass = _config["Smtp:Pass"];
                if (!string.IsNullOrWhiteSpace(user))
                    await client.AuthenticateAsync(user, pass);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                _db.EmailLogs.Add(new EmailLog { ToEmail = toEmail, Template = subject, Success = true });
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email");
                _db.EmailLogs.Add(new EmailLog { ToEmail = toEmail, Template = subject, Success = false, Error = ex.Message });
                await _db.SaveChangesAsync();
            }
        }

        public async Task SendTemplatedEmailAsync(string toEmail, string templateName, Dictionary<string, object> variables)
        {
            try
            {
                var template = await _templateService.GetTemplateAsync(templateName);
                if (template == null)
                {
                    _logger.LogWarning($"Email template '{templateName}' not found");
                    await SendAsync(toEmail, "ITM College Notification", $"<p>Dear Student,</p><p>This is a notification from ITM College.</p>");
                    return;
                }

                var renderedContent = await _templateService.RenderTemplateAsync(templateName, variables);
                await SendAsync(toEmail, template.Subject, renderedContent);

                // Log email with template reference
                var emailLog = new EmailLog
                {
                    ToEmail = toEmail,
                    Template = templateName,
                    EmailTemplateId = template.Id,
                    Success = true,
                    RelatedStudentId = variables.GetValueOrDefault("StudentId")?.ToString()
                };
                _db.EmailLogs.Add(emailLog);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send templated email '{templateName}' to {toEmail}");

                var emailLog = new EmailLog
                {
                    ToEmail = toEmail,
                    Template = templateName,
                    Success = false,
                    Error = ex.Message,
                    RelatedStudentId = variables.GetValueOrDefault("StudentId")?.ToString()
                };
                _db.EmailLogs.Add(emailLog);
                await _db.SaveChangesAsync();
            }
        }
    }

    public class FeedbackService : IFeedbackService
    {
        private readonly ILogger<FeedbackService> _logger;
        public FeedbackService(ILogger<FeedbackService> logger) { _logger = logger; }
        public async Task<(string sentiment, string? summary)> AnalyzeAsync(string message)
        {
            // Placeholder: integrate OpenAI client using config (kept simple for now)
            await Task.CompletedTask;
            var lower = message.ToLowerInvariant();
            var sentiment = lower.Contains("good") || lower.Contains("great") ? "Positive" : lower.Contains("bad") ? "Negative" : "Neutral";
            var summary = message.Length > 140 ? message.Substring(0, 140) + "..." : message;
            return (sentiment, summary);
        }
    }

    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<PaymentService> _logger;
        private readonly IConfiguration _config;
        public PaymentService(AppDbContext db, ILogger<PaymentService> logger, IConfiguration config)
        {
            _db = db; _logger = logger; _config = config;
        }
        public async Task<string> CreateOrderAsync(string studentId, decimal amount, string currency)
        {
            var payment = new Payment { StudentId = studentId, Amount = amount, Currency = currency, Status = PaymentStatus.Pending };
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync();
            payment.OrderId = payment.Id.ToString();
            await _db.SaveChangesAsync();
            try
            {
                // Create PayPal order in Sandbox for testing
                var clientId = _config["PayPal:ClientId"];
                var secret = _config["PayPal:Secret"];
                var environment = new PayPalCheckoutSdk.Core.SandboxEnvironment(clientId, secret);
                var client = new PayPalCheckoutSdk.Core.PayPalHttpClient(environment);
                var orderRequest = new PayPalCheckoutSdk.Orders.OrdersCreateRequest();
                orderRequest.Prefer("return=representation");
                orderRequest.RequestBody(new PayPalCheckoutSdk.Orders.OrderRequest
                {
                    CheckoutPaymentIntent = "CAPTURE",
                    PurchaseUnits = new System.Collections.Generic.List<PayPalCheckoutSdk.Orders.PurchaseUnitRequest>
                    {
                        new PayPalCheckoutSdk.Orders.PurchaseUnitRequest
                        {
                            CustomId = studentId,
                            AmountWithBreakdown = new PayPalCheckoutSdk.Orders.AmountWithBreakdown
                            {
                                CurrencyCode = currency,
                                Value = amount.ToString("0.00")
                            }
                        }
                    },
                    ApplicationContext = new PayPalCheckoutSdk.Orders.ApplicationContext
                    {
                        BrandName = "ITM College",
                        LandingPage = "LOGIN",
                        UserAction = "PAY_NOW"
                    }
                });
                var response = await client.Execute(orderRequest);
                var result = response.Result<PayPalCheckoutSdk.Orders.Order>();
                var approve = result.Links?.FirstOrDefault(l => string.Equals(l.Rel, "approve", StringComparison.OrdinalIgnoreCase))?.Href;
                if (!string.IsNullOrWhiteSpace(approve))
                {
                    payment.OrderId = result.Id;
                    await _db.SaveChangesAsync();
                    return approve!; // return approval URL for redirect
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating PayPal order");
            }
            return payment.OrderId!;
        }
        public async Task HandleWebhookAsync(string rawPayload, IDictionary<string, string> headers)
        {
            // Basic test verification placeholder
            headers.TryGetValue("paypal-transmission-id", out var transmissionId);
            bool hasTransmission = !string.IsNullOrWhiteSpace(transmissionId);
            var log = new PayPalTransaction { RawPayload = rawPayload, SignatureValid = hasTransmission, WebhookEventId = transmissionId };
            _db.PayPalTransactions.Add(log);
            // Try to mark payment completed based on payload (sandbox test)
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(rawPayload);
                var root = doc.RootElement;
                var eventType = root.GetProperty("event_type").GetString();
                if (string.Equals(eventType, "PAYMENT.CAPTURE.COMPLETED", StringComparison.OrdinalIgnoreCase))
                {
                    string? orderId = null;
                    if (root.TryGetProperty("resource", out var res))
                    {
                        if (res.TryGetProperty("supplementary_data", out var sup) && sup.TryGetProperty("related_ids", out var rel) && rel.TryGetProperty("order_id", out var ordEl))
                        {
                            orderId = ordEl.GetString();
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(orderId))
                    {
                        var pay = await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);
                        if (pay != null)
                        {
                            pay.Status = PaymentStatus.Completed;
                            pay.CompletedAtUtc = DateTime.UtcNow;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse webhook payload");
            }
            await _db.SaveChangesAsync();
        }
    }

    public class ClassAssignmentService : IClassAssignmentService
    {
        private readonly AppDbContext _db;
        public ClassAssignmentService(AppDbContext db) { _db = db; }
        public async Task AssignAsync(string studentId, string courseCode)
        {
            // Simple placeholder: ensure a class exists; real assignment would map student to class
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Code == courseCode);
            if (course == null) return;
            var section = await _db.ClassSections.FirstOrDefaultAsync(s => s.CourseId == course.Id);
            if (section == null)
            {
                _db.ClassSections.Add(new ClassSection { CourseId = course.Id, Section = "1A", Capacity = 50 });
                await _db.SaveChangesAsync();
            }
        }
    }

    public class StudentAccountService : IStudentAccountService
    {
        private readonly AppDbContext _db;
        private readonly IEmailService _email;
        public StudentAccountService(AppDbContext db, IEmailService email) { _db = db; _email = email; }
        public async Task CreateOrResetStudentAccountAsync(string studentEmail, string studentId)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == studentEmail);
            var plain = Convert.ToBase64String(Guid.NewGuid().ToByteArray())[..12];
            var hash = BCrypt.Net.BCrypt.HashPassword(plain);
            if (user == null)
            {
                user = new User { Email = studentEmail, UserName = studentEmail, Role = UserRole.Student, StudentId = studentId, IsActive = true };
                _db.Users.Add(user);
            }
            else
            {
                user.PasswordHash = hash;
                user.StudentId = studentId;
            }
            await _db.SaveChangesAsync();
            await _email.SendAsync(studentEmail, "Your ITM College Account", $"<p>Email: {studentEmail}<br/>Password: {plain}</p>");
        }
    }
}


