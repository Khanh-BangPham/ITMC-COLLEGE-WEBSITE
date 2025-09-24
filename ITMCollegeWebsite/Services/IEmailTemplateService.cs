using ITMCollegeWebsite.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ITMCollegeWebsite.Services
{
    public interface IEmailTemplateService
    {
        Task<EmailTemplate?> GetTemplateAsync(string name);
        Task<string> RenderTemplateAsync(string templateName, Dictionary<string, object> variables);
        Task<string> RenderTemplateWithAIAsync(string templateName, Dictionary<string, object> variables);
        Task<List<EmailTemplate>> GetAllTemplatesAsync();
        Task<EmailTemplate> CreateTemplateAsync(EmailTemplate template);
        Task<EmailTemplate> UpdateTemplateAsync(EmailTemplate template);
        Task DeleteTemplateAsync(Guid id);
    }
}