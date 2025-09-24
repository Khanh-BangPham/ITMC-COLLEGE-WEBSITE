using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public class EmailTemplateService : IEmailTemplateService
    {
        private readonly AppDbContext _db;
        private readonly IAiContentService _ai;
        private readonly ILogger<EmailTemplateService> _logger;

        public EmailTemplateService(AppDbContext db, IAiContentService ai, ILogger<EmailTemplateService> logger)
        {
            _db = db;
            _ai = ai;
            _logger = logger;
        }

        public async Task<EmailTemplate?> GetTemplateAsync(string name)
        {
            return await _db.EmailTemplates
                .FirstOrDefaultAsync(t => t.Name == name && t.IsActive);
        }

        public async Task<List<EmailTemplate>> GetAllTemplatesAsync()
        {
            return await _db.EmailTemplates
                .Where(t => t.IsActive)
                .OrderBy(t => t.Category)
                .ThenBy(t => t.Name)
                .ToListAsync();
        }

        public async Task<string> RenderTemplateAsync(string templateName, Dictionary<string, object> variables)
        {
            var template = await GetTemplateAsync(templateName);
            if (template == null)
            {
                _logger.LogWarning($"Email template '{templateName}' not found");
                return GenerateFallbackEmail(variables);
            }

            if (template.UseAI)
            {
                return await RenderTemplateWithAIAsync(templateName, variables);
            }

            return ReplaceVariables(template.HtmlContent, variables);
        }

        public async Task<string> RenderTemplateWithAIAsync(string templateName, Dictionary<string, object> variables)
        {
            var template = await GetTemplateAsync(templateName);
            if (template == null || string.IsNullOrEmpty(template.AIPromptTemplate))
            {
                return await RenderTemplateAsync(templateName, variables);
            }

            try
            {
                var prompt = ReplaceVariables(template.AIPromptTemplate, variables);
                var recipientName = variables.GetValueOrDefault("RecipientName", "Student")?.ToString() ?? "Student";
                var purpose = variables.GetValueOrDefault("Purpose", templateName)?.ToString() ?? templateName;

                var aiContent = await _ai.GenerateEmailAsync(purpose, recipientName, prompt);
                return aiContent;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"AI generation failed for template '{templateName}', falling back to static template");
                return ReplaceVariables(template.HtmlContent, variables);
            }
        }

        public async Task<EmailTemplate> CreateTemplateAsync(EmailTemplate template)
        {
            _db.EmailTemplates.Add(template);
            await _db.SaveChangesAsync();
            return template;
        }

        public async Task<EmailTemplate> UpdateTemplateAsync(EmailTemplate template)
        {
            _db.EmailTemplates.Update(template);
            await _db.SaveChangesAsync();
            return template;
        }

        public async Task DeleteTemplateAsync(Guid id)
        {
            var template = await _db.EmailTemplates.FindAsync(id);
            if (template != null)
            {
                template.IsActive = false;
                await _db.SaveChangesAsync();
            }
        }

        private string ReplaceVariables(string content, Dictionary<string, object> variables)
        {
            if (string.IsNullOrEmpty(content)) return content;

            foreach (var variable in variables)
            {
                var placeholder = $"{{{{{variable.Key}}}}}";
                var value = variable.Value?.ToString() ?? "";
                content = content.Replace(placeholder, value);
            }

            return content;
        }

        private string GenerateFallbackEmail(Dictionary<string, object> variables)
        {
            var recipientName = variables.GetValueOrDefault("RecipientName", "Student")?.ToString() ?? "Student";
            var subject = variables.GetValueOrDefault("Subject", "ITM College Notification")?.ToString() ?? "ITM College Notification";
            var message = variables.GetValueOrDefault("Message", "")?.ToString() ?? "";

            return $@"
                <html>
                <body>
                    <h2>ITM College</h2>
                    <p>Dear {recipientName},</p>
                    <p>{message}</p>
                    <p>Best regards,<br/>ITM College Administration</p>
                </body>
                </html>";
        }
    }
}