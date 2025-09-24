using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class LibraryController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Search(string query)
        {
            return View();
        }

        public IActionResult BookDetails(int bookId)
        {
            return View();
        }

        [HttpPost]
        public IActionResult ReserveBook(int bookId)
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult MyReservations()
        {
            return View();
        }

        public IActionResult DigitalBooks()
        {
            return View();
        }

        public IActionResult ReadOnline(int bookId)
        {
            return View();
        }

        [HttpPost]
        public IActionResult ReturnBook(int reservationId)
        {
            return RedirectToAction(nameof(MyReservations));
        }

        public IActionResult History()
        {
            return View();
        }

        public IActionResult Fines()
        {
            return View();
        }
    }
}