using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PaymentsController : Controller
    {
        private readonly AppDbContext _db;
        public PaymentsController(AppDbContext db) { _db = db; }
        public async Task<IActionResult> Index()
        {
            var list = await _db.Payments.AsNoTracking().OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
            return View(list);
        }

        public async Task<FileResult> ExportExcel()
        {
            var list = await _db.Payments.AsNoTracking().OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
            var rows = list.Select(p => new (string header, string value)[]
            {
                ("StudentId", p.StudentId),
                ("OrderId", p.OrderId ?? string.Empty),
                ("Amount", p.Amount.ToString("0.00")),
                ("Currency", p.Currency),
                ("Status", p.Status.ToString()),
                ("CreatedAt", p.CreatedAtUtc.ToString("u"))
            });
            var bytes = ExcelExporter.Export("Payments", rows);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Payments.xlsx");
        }
    }
}


