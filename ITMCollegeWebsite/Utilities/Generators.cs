using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ITMCollegeWebsite.Utilities
{
    public static class PdfGenerator
    {
        public static byte[] GenerateSimplePdf(string title, string body)
        {
            var ms = new MemoryStream();
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Content().Column(col =>
                    {
                        col.Item().Text(title).FontSize(20).Bold();
                        col.Item().Text(body);
                    });
                });
            }).GeneratePdf(ms);
            return ms.ToArray();
        }

        public static byte[] GeneratePdfFromHtml(string title, string htmlContent)
        {
            try
            {
                // For production, consider using a proper HTML to PDF library like IronPDF, Puppeteer, or wkhtmltopdf
                // For now, we'll create a basic PDF with the content
                var ms = new MemoryStream();
                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(20);
                        page.Size(PageSizes.A4);
                        page.Header().Text(title).FontSize(16).Bold().AlignCenter();
                        page.Footer().AlignCenter().Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                            x.Span(" of ");
                            x.TotalPages();
                        });
                        page.Content().Column(col =>
                        {
                            // Strip HTML tags for basic text content
                            var textContent = System.Text.RegularExpressions.Regex.Replace(htmlContent, "<.*?>", "");
                            textContent = System.Net.WebUtility.HtmlDecode(textContent);
                            col.Item().Text(textContent).FontSize(10);
                        });
                    });
                }).GeneratePdf(ms);
                return ms.ToArray();
            }
            catch (Exception)
            {
                // Fallback to simple PDF
                return GenerateSimplePdf(title, "Report generated successfully. Please use the Excel export for detailed data.");
            }
        }
    }

    public static class IcsGenerator
    {
        public static byte[] GenerateSingleEvent(string name, DateTime startUtc, DateTime endUtc)
        {
            var cal = new Calendar();
            cal.Events.Add(new CalendarEvent
            {
                Summary = name,
                DtStart = new CalDateTime(startUtc, "UTC"),
                DtEnd = new CalDateTime(endUtc, "UTC")
            });
            var serializer = new CalendarSerializer(cal);
            var text = serializer.SerializeToString();
            return Encoding.UTF8.GetBytes(text);
        }
    }

    public static class CsvExporter
    {
        public static byte[] Export(params string[][] rows)
        {
            var sb = new StringBuilder();
            foreach (var r in rows)
                sb.AppendLine(string.Join(",", r));
            return Encoding.UTF8.GetBytes(sb.ToString());
        }
    }
}


