using System.Linq;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace ITMCollegeWebsite.Controllers
{
    public class MeritController : Controller
    {
        private readonly AppDbContext _db;
        public MeritController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string? sort = "rank")
        {
            var q = _db.MeritList.Where(m => m.Published);
            var list = sort == "score" ? await q.OrderByDescending(m => m.Score).ToListAsync() : await q.OrderBy(m => m.Rank).ToListAsync();
            ViewBag.Sort = sort;
            return View(list);
        }

        public async Task<FileResult> ExportCsv()
        {
            var data = await _db.MeritList.Where(m => m.Published).OrderBy(m => m.Rank).ToListAsync();
            var rows = new List<string[]> { new[] { "Rank", "StudentId", "Name", "Score" } };
            rows.AddRange(data.Select(d => new[] { d.Rank.ToString(), d.StudentId, d.StudentName, d.Score.ToString("0.00") }));
            var bytes = CsvExporter.Export(rows.ToArray());
            return File(bytes, "text/csv", "MeritList.csv");
        }

        public async Task<FileResult> ExportExcel()
        {
            var data = await _db.MeritList.Where(m => m.Published).OrderBy(m => m.Rank).ToListAsync();
            var rows = data.Select(d => new (string header, string value)[]
            {
                ("Rank", d.Rank.ToString()), ("StudentId", d.StudentId), ("Name", d.StudentName), ("Score", d.Score.ToString("0.00"))
            });
            var bytes = ExcelExporter.Export("MeritList", rows);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MeritList.xlsx");
        }
    }
}
