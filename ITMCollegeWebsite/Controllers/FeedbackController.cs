using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITMCollegeWebsite.Controllers
{
    public class FeedbackController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IFeedbackService _ai;
        public FeedbackController(AppDbContext db, IFeedbackService ai) { _db = db; _ai = ai; }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string name, string email, int rating, string message)
        {
            var fb = new Feedback { Name = name, Email = email, Rating = rating, Message = message };
            _db.Feedback.Add(fb);
            await _db.SaveChangesAsync();
            var (sentiment, summary) = await _ai.AnalyzeAsync(message);
            _db.FeedbackAnalyses.Add(new FeedbackAnalysis { FeedbackId = fb.Id, Sentiment = sentiment, Summary = summary });
            await _db.SaveChangesAsync();
            TempData["Thanks"] = true;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(string name, string email, int rating, string message)
        {
            var fb = new Feedback { Name = name, Email = email, Rating = rating, Message = message };
            _db.Feedback.Add(fb);
            await _db.SaveChangesAsync();
            var (sentiment, summary) = await _ai.AnalyzeAsync(message);
            _db.FeedbackAnalyses.Add(new FeedbackAnalysis { FeedbackId = fb.Id, Sentiment = sentiment, Summary = summary });
            await _db.SaveChangesAsync();
            TempData["Thanks"] = true;
            return RedirectToAction("Index");
        }
    }
}
