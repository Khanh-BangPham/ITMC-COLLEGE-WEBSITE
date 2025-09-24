using Microsoft.AspNetCore.Mvc;

namespace ITMCollegeWebsite.Controllers
{
    public class LegalController : Controller
    {
        public IActionResult Privacy()
        {
            ViewData["Title"] = "Privacy Policy";
            return View();
        }

        public IActionResult Terms()
        {
            ViewData["Title"] = "Terms of Use";
            return View();
        }

        public IActionResult Accessibility()
        {
            ViewData["Title"] = "Accessibility Statement";
            return View();
        }
    }
}