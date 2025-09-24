using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ITMCollegeWebsite.Services
{
    public interface IAiContentService
    {
        Task<string> GenerateEmailAsync(string purpose, string recipientName, string extraContext);
    }

    public class AiContentService : IAiContentService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<AiContentService> _logger;
        public AiContentService(IConfiguration config, ILogger<AiContentService> logger)
        { _config = config; _logger = logger; }

        public async Task<string> GenerateEmailAsync(string purpose, string recipientName, string extraContext)
        {
            try
            {
                var apiKey = _config["OpenAI:ApiKey"];
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    return $"<p>Dear {recipientName},</p><p>{purpose}: {extraContext}</p>";
                }
                var model = _config["OpenAI:Model"] ?? "gpt-4o-mini";
                var sys = "You are an assistant that writes short, warm, professional college emails in HTML. Keep it under 150 words.";
                var user = $"Purpose: {purpose}. Recipient: {recipientName}. Context: {extraContext}. Write HTML body only.";

                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                http.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");
                var payload = new
                {
                    model = model,
                    messages = new object[]
                    {
                        new { role = "system", content = sys },
                        new { role = "user", content = user }
                    }
                };
                var json = JsonSerializer.Serialize(payload);
                var resp = await http.PostAsync("https://api.openai.com/v1/chat/completions", new StringContent(json, Encoding.UTF8, "application/json"));
                if (!resp.IsSuccessStatusCode)
                {
                    return $"<p>Dear {recipientName},</p><p>{purpose}: {extraContext}</p>";
                }
                var body = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                return string.IsNullOrWhiteSpace(content) ? $"<p>Dear {recipientName},</p><p>{purpose}: {extraContext}</p>" : content;
            }
            catch (System.Exception ex)
            {
                _logger.LogWarning(ex, "AI generation failed");
                return $"<p>Dear {recipientName},</p><p>{purpose}: {extraContext}</p>";
            }
        }
    }
}


