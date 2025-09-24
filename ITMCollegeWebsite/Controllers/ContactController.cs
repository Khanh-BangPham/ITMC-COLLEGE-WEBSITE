using ITMCollegeWebsite.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITMCollegeWebsite.Controllers
{
    public class ContactController : Controller
    {
        private readonly IEmailService _email;
        public ContactController(IEmailService email) { _email = email; }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string name, string email, string message)
        {
            await _email.SendAsync("admissions@itmcollege.edu", "Contact Us Message", $"<p><b>{name}</b> ({email}) says:</p><p>{message}</p>");
            TempData["Sent"] = true;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitContact(string name, string email, string message)
        {
            await _email.SendAsync("admissions@itmcollege.edu", "Contact Us Message", $"<p><b>{name}</b> ({email}) says:</p><p>{message}</p>");
            TempData["Sent"] = true;
            return RedirectToAction("Index");
        }
    }
}
