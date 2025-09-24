using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class TimetableController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<TimetableController> _logger;

        public TimetableController(AppDbContext db, UserManager<User> userManager, ILogger<TimetableController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Get timetable entries for the student's course
                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode)
                    .AsNoTracking()
                    .ToListAsync();

                // Get enrolled subjects for filtering
                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                // Filter entries to only show subjects the student is enrolled in
                var relevantEntries = timetableEntries
                    .Where(t => string.IsNullOrEmpty(t.SubjectCode) || enrolledSubjectCodes.Contains(t.SubjectCode))
                    .ToList();

                var weeklySchedule = OrganizeWeeklySchedule(relevantEntries);

                var model = new ITMCollegeWebsite.ViewModels.StudentTimetableViewModel
                {
                    StudentName = currentUser.FirstName + " " + currentUser.LastName,
                    StudentId = currentUser.StudentId,
                    Course = admission.CourseCode,
                    CourseName = admission.CourseCode,
                    Semester = "1", // Default semester for admission
                    CurrentSemester = "1", // Default semester for admission
                    MondaySlots = GetDaySlots(relevantEntries, "Monday"),
                    TuesdaySlots = GetDaySlots(relevantEntries, "Tuesday"),
                    WednesdaySlots = GetDaySlots(relevantEntries, "Wednesday"),
                    ThursdaySlots = GetDaySlots(relevantEntries, "Thursday"),
                    FridaySlots = GetDaySlots(relevantEntries, "Friday"),
                    SaturdaySlots = GetDaySlots(relevantEntries, "Saturday")
                };

                ViewBag.ViewType = "weekly";
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading timetable");
                TempData["Error"] = "Unable to load timetable.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        public async Task<IActionResult> WeekView(DateTime? weekStart = null)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var targetWeek = weekStart ?? GetCurrentWeekStart();
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var relevantEntries = timetableEntries
                    .Where(t => string.IsNullOrEmpty(t.SubjectCode) || enrolledSubjectCodes.Contains(t.SubjectCode))
                    .ToList();

                var weeklySchedule = OrganizeWeeklySchedule(relevantEntries);

                var model = new WeeklyTimetableViewModel
                {
                    StudentId = currentUser.StudentId,
                    WeekStart = targetWeek,
                    WeekEnd = targetWeek.AddDays(6),
                    WeeklySchedule = weeklySchedule,
                    TimeSlots = GenerateTimeSlots(),
                    PreviousWeek = targetWeek.AddDays(-7),
                    NextWeek = targetWeek.AddDays(7)
                };

                ViewBag.ViewType = "weekly";
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading week view");
                TempData["Error"] = "Unable to load week view.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> MonthView(int? year = null, int? month = null)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var targetDate = new DateTime(year ?? DateTime.UtcNow.Year, month ?? DateTime.UtcNow.Month, 1);
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var relevantEntries = timetableEntries
                    .Where(t => string.IsNullOrEmpty(t.SubjectCode) || enrolledSubjectCodes.Contains(t.SubjectCode))
                    .ToList();

                var monthlyCalendar = GenerateMonthlyCalendar(targetDate, relevantEntries);

                var model = new MonthlyTimetableViewModel
                {
                    StudentId = currentUser.StudentId,
                    Year = targetDate.Year,
                    Month = targetDate.Month,
                    MonthName = targetDate.ToString("MMMM yyyy"),
                    MonthlyCalendar = monthlyCalendar,
                    PreviousMonth = targetDate.AddMonths(-1),
                    NextMonth = targetDate.AddMonths(1)
                };

                ViewBag.ViewType = "monthly";
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading month view");
                TempData["Error"] = "Unable to load month view.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> DayView(DateTime? date = null)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var targetDate = date ?? DateTime.UtcNow.Date;
                var dayOfWeek = GetDayOfWeekShort(targetDate.DayOfWeek);

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode && t.Day == dayOfWeek)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var relevantEntries = timetableEntries
                    .Where(t => string.IsNullOrEmpty(t.SubjectCode) || enrolledSubjectCodes.Contains(t.SubjectCode))
                    .OrderBy(t => t.StartTime)
                    .ToList();

                var daySchedule = relevantEntries.Select(t => new TimetableEntryViewModel
                {
                    Id = t.Id,
                    SubjectCode = t.SubjectCode ?? "General",
                    SubjectName = GetSubjectName(t.SubjectCode),
                    StartTime = t.StartTime,
                    EndTime = t.EndTime,
                    Room = t.Room ?? "TBA",
                    TeacherName = t.ClassSection?.Teacher?.FullName ?? "TBA",
                    Day = t.Day.ToString(),
                    Section = t.ClassSection?.Section ?? ""
                }).ToList();

                var model = new DailyTimetableViewModel
                {
                    StudentId = currentUser.StudentId,
                    Date = targetDate,
                    DayName = targetDate.ToString("dddd, MMMM dd, yyyy"),
                    DaySchedule = daySchedule,
                    PreviousDay = targetDate.AddDays(-1),
                    NextDay = targetDate.AddDays(1),
                    TotalClasses = daySchedule.Count
                };

                ViewBag.ViewType = "daily";
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading day view");
                TempData["Error"] = "Unable to load day view.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportTimetable(string format)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return NotFound();
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                if (admission == null)
                {
                    return NotFound();
                }

                var timetableEntries = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .Where(t => t.ClassSection!.Course!.Code == admission.CourseCode)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjectCodes = enrolledSubjects.Select(es => es.SubjectCode).ToHashSet();

                var relevantEntries = timetableEntries
                    .Where(t => string.IsNullOrEmpty(t.SubjectCode) || enrolledSubjectCodes.Contains(t.SubjectCode))
                    .OrderBy(t => t.Day)
                    .ThenBy(t => t.StartTime)
                    .ToList();

                if (format.ToLower() == "pdf")
                {
                    var timetableContent = GenerateTimetableContent(relevantEntries, currentUser.StudentId, admission.FirstName, admission.LastName);
                    var pdf = PdfGenerator.GenerateSimplePdf("Student Timetable", timetableContent);
                    return File(pdf, "application/pdf", $"Timetable_{currentUser.StudentId}_{DateTime.UtcNow:yyyyMMdd}.pdf");
                }
                else if (format.ToLower() == "excel")
                {
                    var rows = relevantEntries.Select(t => new (string header, string value)[]
                    {
                        ("Day", t.Day.ToString()),
                        ("Time", $"{t.StartTime} - {t.EndTime}"),
                        ("Subject", t.SubjectCode ?? "General"),
                        ("Room", t.Room ?? "TBA"),
                        ("Teacher", t.ClassSection?.Teacher?.FullName ?? "TBA"),
                        ("Section", t.ClassSection?.Section ?? "")
                    });

                    var excelBytes = ExcelExporter.Export("Student Timetable", rows);
                    return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                              $"Timetable_{currentUser.StudentId}_{DateTime.UtcNow:yyyyMMdd}.xlsx");
                }

                return BadRequest("Invalid format");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting timetable");
                return StatusCode(500, "Error exporting timetable");
            }
        }

        public async Task<IActionResult> ClassDetails(Guid classId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var timetableEntry = await _db.TimetableEntries
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Course)
                    .Include(t => t.ClassSection)
                        .ThenInclude(cs => cs!.Teacher)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == classId);

                if (timetableEntry == null)
                {
                    return NotFound();
                }

                // Verify student is enrolled in this course
                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId &&
                                           a.CourseCode == timetableEntry.ClassSection!.Course!.Code);

                if (admission == null)
                {
                    return Forbid();
                }

                var subject = await _db.Subjects
                    .Include(s => s.Faculty)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Code == timetableEntry.SubjectCode);

                var model = new ClassDetailsViewModel
                {
                    TimetableEntryId = timetableEntry.Id,
                    SubjectCode = timetableEntry.SubjectCode ?? "General",
                    SubjectName = subject?.Name ?? "General Class",
                    Day = timetableEntry.Day.ToString(),
                    StartTime = timetableEntry.StartTime,
                    EndTime = timetableEntry.EndTime,
                    Duration = CalculateDuration(timetableEntry.StartTime, timetableEntry.EndTime),
                    Room = timetableEntry.Room ?? "TBA",
                    RoomType = GetRoomType(timetableEntry.Room),
                    TeacherName = timetableEntry.ClassSection?.Teacher?.FullName ?? "TBA",
                    TeacherEmail = timetableEntry.ClassSection?.Teacher?.Email ?? "",
                    Section = timetableEntry.ClassSection?.Section ?? "",
                    CourseCode = timetableEntry.ClassSection?.Course?.Code ?? "",
                    CourseName = timetableEntry.ClassSection?.Course?.Name ?? "",
                    Credits = subject?.Credits ?? 0,
                    Description = subject?.Description ?? "",
                    Prerequisites = subject?.Prerequisites ?? ""
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading class details");
                TempData["Error"] = "Unable to load class details.";
                return RedirectToAction(nameof(Index));
            }
        }

        public IActionResult RoomDetails(string roomNumber)
        {
            try
            {
                // In a real implementation, you'd have a Rooms table
                var model = new RoomDetailsViewModel
                {
                    RoomNumber = roomNumber,
                    RoomName = $"Room {roomNumber}",
                    Building = GetBuildingFromRoom(roomNumber),
                    Floor = GetFloorFromRoom(roomNumber),
                    Capacity = GetRoomCapacity(roomNumber),
                    Type = GetRoomType(roomNumber),
                    Equipment = GetRoomEquipment(roomNumber),
                    Location = $"Building {GetBuildingFromRoom(roomNumber)}, Floor {GetFloorFromRoom(roomNumber)}"
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading room details");
                TempData["Error"] = "Unable to load room details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPersonalEvent(PersonalEventViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check your input.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd save this to a PersonalEvents table
                _logger.LogInformation("Personal event added for student {StudentId}: {Title} on {Date}",
                    currentUser.StudentId, model.Title, model.Date);

                TempData["Success"] = "Personal event added successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding personal event");
                TempData["Error"] = "Failed to add personal event.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePersonalEvent(int eventId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd remove from PersonalEvents table
                _logger.LogInformation("Personal event {EventId} removed for student {StudentId}",
                    eventId, currentUser.StudentId);

                TempData["Success"] = "Personal event removed successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing personal event");
                TempData["Error"] = "Failed to remove personal event.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Helper methods
        private DateTime GetCurrentWeekStart()
        {
            var today = DateTime.UtcNow.Date;
            var diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            return today.AddDays(-1 * diff);
        }

        private DayOfWeekShort GetDayOfWeekShort(DayOfWeek dayOfWeek)
        {
            return dayOfWeek switch
            {
                DayOfWeek.Monday => DayOfWeekShort.Mon,
                DayOfWeek.Tuesday => DayOfWeekShort.Tue,
                DayOfWeek.Wednesday => DayOfWeekShort.Wed,
                DayOfWeek.Thursday => DayOfWeekShort.Thu,
                DayOfWeek.Friday => DayOfWeekShort.Fri,
                DayOfWeek.Saturday => DayOfWeekShort.Sat,
                DayOfWeek.Sunday => DayOfWeekShort.Sun,
                _ => DayOfWeekShort.Mon
            };
        }

        private DayOfWeekShort GetDayOfWeekShortFromString(string dayName)
        {
            return dayName.ToLower() switch
            {
                "monday" => DayOfWeekShort.Mon,
                "tuesday" => DayOfWeekShort.Tue,
                "wednesday" => DayOfWeekShort.Wed,
                "thursday" => DayOfWeekShort.Thu,
                "friday" => DayOfWeekShort.Fri,
                "saturday" => DayOfWeekShort.Sat,
                "sunday" => DayOfWeekShort.Sun,
                _ => DayOfWeekShort.Mon
            };
        }

        private List<WeeklyScheduleDay> OrganizeWeeklySchedule(List<TimetableEntry> entries)
        {
            var days = new List<WeeklyScheduleDay>();

            foreach (DayOfWeekShort day in Enum.GetValues<DayOfWeekShort>())
            {
                var dayEntries = entries
                    .Where(e => e.Day == day)
                    .OrderBy(e => e.StartTime)
                    .Select(e => new TimetableEntryViewModel
                    {
                        Id = e.Id,
                        SubjectCode = e.SubjectCode ?? "General",
                        SubjectName = GetSubjectName(e.SubjectCode),
                        StartTime = e.StartTime,
                        EndTime = e.EndTime,
                        Room = e.Room ?? "TBA",
                        TeacherName = e.ClassSection?.Teacher?.FullName ?? "TBA",
                        Day = day.ToString(),
                        Section = e.ClassSection?.Section ?? ""
                    }).ToList();

                days.Add(new WeeklyScheduleDay
                {
                    Day = day,
                    DayName = day.ToString(),
                    Classes = dayEntries
                });
            }

            return days;
        }

        private List<string> GenerateTimeSlots()
        {
            var timeSlots = new List<string>();
            for (int hour = 8; hour <= 18; hour++)
            {
                timeSlots.Add($"{hour:D2}:00");
                timeSlots.Add($"{hour:D2}:30");
            }
            return timeSlots;
        }

        private List<MonthlyCalendarDay> GenerateMonthlyCalendar(DateTime monthStart, List<TimetableEntry> entries)
        {
            var calendar = new List<MonthlyCalendarDay>();
            var firstDayOfMonth = new DateTime(monthStart.Year, monthStart.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

            // Add days from previous month to fill the week
            var startDate = firstDayOfMonth.AddDays(-(int)firstDayOfMonth.DayOfWeek);

            // Generate 42 days (6 weeks) to ensure full calendar
            for (int i = 0; i < 42; i++)
            {
                var currentDate = startDate.AddDays(i);
                var dayOfWeek = GetDayOfWeekShort(currentDate.DayOfWeek);

                var dayClasses = entries
                    .Where(e => e.Day == dayOfWeek)
                    .Select(e => new TimetableEntryViewModel
                    {
                        Id = e.Id,
                        SubjectCode = e.SubjectCode ?? "General",
                        StartTime = e.StartTime,
                        EndTime = e.EndTime,
                        Room = e.Room ?? "TBA"
                    }).ToList();

                calendar.Add(new MonthlyCalendarDay
                {
                    Date = currentDate,
                    Day = currentDate.Day,
                    IsCurrentMonth = currentDate.Month == monthStart.Month,
                    IsToday = currentDate.Date == DateTime.UtcNow.Date,
                    Classes = dayClasses,
                    ClassCount = dayClasses.Count
                });
            }

            return calendar;
        }

        private string GetSubjectName(string? subjectCode)
        {
            if (string.IsNullOrEmpty(subjectCode))
                return "General Class";

            // In a real implementation, you'd fetch from database
            return subjectCode switch
            {
                "CS101" => "Computer Science Fundamentals",
                "MATH101" => "Mathematics I",
                "ENG101" => "English Communication",
                "PHY101" => "Physics I",
                _ => subjectCode
            };
        }

        private string CalculateDuration(string startTime, string endTime)
        {
            if (TimeSpan.TryParse(startTime, out var start) && TimeSpan.TryParse(endTime, out var end))
            {
                var duration = end - start;
                return $"{duration.TotalHours:F1} hours";
            }
            return "Unknown";
        }

        private string GetRoomType(string? roomNumber)
        {
            if (string.IsNullOrEmpty(roomNumber))
                return "Unknown";

            if (roomNumber.Contains("LAB", StringComparison.OrdinalIgnoreCase))
                return "Laboratory";
            if (roomNumber.Contains("AUD", StringComparison.OrdinalIgnoreCase))
                return "Auditorium";
            if (roomNumber.Contains("SEM", StringComparison.OrdinalIgnoreCase))
                return "Seminar Room";

            return "Classroom";
        }

        private string GetBuildingFromRoom(string? roomNumber)
        {
            if (string.IsNullOrEmpty(roomNumber))
                return "Unknown";

            if (roomNumber.StartsWith("A"))
                return "A";
            if (roomNumber.StartsWith("B"))
                return "B";
            if (roomNumber.StartsWith("C"))
                return "C";

            return "Main";
        }

        private int GetFloorFromRoom(string? roomNumber)
        {
            if (string.IsNullOrEmpty(roomNumber) || roomNumber.Length < 2)
                return 1;

            if (char.IsDigit(roomNumber[1]))
                return int.Parse(roomNumber[1].ToString());

            return 1;
        }

        private int GetRoomCapacity(string? roomNumber)
        {
            var roomType = GetRoomType(roomNumber);
            return roomType switch
            {
                "Laboratory" => 30,
                "Auditorium" => 200,
                "Seminar Room" => 25,
                _ => 50
            };
        }

        private List<string> GetRoomEquipment(string? roomNumber)
        {
            var roomType = GetRoomType(roomNumber);
            return roomType switch
            {
                "Laboratory" => new List<string> { "Computers", "Projector", "Whiteboard", "Internet Access", "Software Tools" },
                "Auditorium" => new List<string> { "Projector", "Sound System", "Microphones", "Stage", "Recording Equipment" },
                "Seminar Room" => new List<string> { "Projector", "Whiteboard", "Conference Table", "Video Conferencing" },
                _ => new List<string> { "Projector", "Whiteboard", "Chairs", "Desks" }
            };
        }

        private string GenerateTimetableContent(List<TimetableEntry> entries, string studentId, string firstName, string lastName)
        {
            var content = $@"
STUDENT TIMETABLE
ITM College

Student ID: {studentId}
Student Name: {firstName} {lastName}
Generated: {DateTime.UtcNow:MMMM dd, yyyy}

WEEKLY SCHEDULE:

";

            foreach (DayOfWeekShort day in Enum.GetValues<DayOfWeekShort>())
            {
                var dayEntries = entries.Where(e => e.Day == day).OrderBy(e => e.StartTime).ToList();
                content += $"\n{day}:\n";

                if (dayEntries.Any())
                {
                    foreach (var entry in dayEntries)
                    {
                        content += $"  {entry.StartTime} - {entry.EndTime}: {entry.SubjectCode ?? "General"} ({entry.Room ?? "TBA"})\n";
                    }
                }
                else
                {
                    content += "  No classes scheduled\n";
                }
            }

            return content;
        }

        private List<ITMCollegeWebsite.ViewModels.TimetableSlotViewModel> GetDaySlots(List<TimetableEntry> entries, string day)
        {
            var dayOfWeekShort = GetDayOfWeekShortFromString(day);
            var dayEntries = entries.Where(e => e.Day == dayOfWeekShort).OrderBy(e => e.StartTime).ToList();
            var slots = new List<ITMCollegeWebsite.ViewModels.TimetableSlotViewModel>();

            foreach (var entry in dayEntries)
            {
                slots.Add(new ITMCollegeWebsite.ViewModels.TimetableSlotViewModel
                {
                    Time = $"{entry.StartTime} - {entry.EndTime}",
                    Subject = entry.SubjectCode ?? "General",
                    Teacher = entry.ClassSection?.Teacher?.FullName ?? "TBA",
                    Room = entry.Room ?? "TBA",
                    Type = "Lecture" // Default type
                });
            }

            return slots;
        }
    }

    // ViewModels for TimetableController
    public class WeeklyTimetableViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }
        public List<WeeklyScheduleDay> WeeklySchedule { get; set; } = new();
        public List<string> TimeSlots { get; set; } = new();
        public DateTime PreviousWeek { get; set; }
        public DateTime NextWeek { get; set; }
    }

    public class MonthlyTimetableViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public List<MonthlyCalendarDay> MonthlyCalendar { get; set; } = new();
        public DateTime PreviousMonth { get; set; }
        public DateTime NextMonth { get; set; }
    }

    public class DailyTimetableViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string DayName { get; set; } = string.Empty;
        public List<TimetableEntryViewModel> DaySchedule { get; set; } = new();
        public DateTime PreviousDay { get; set; }
        public DateTime NextDay { get; set; }
        public int TotalClasses { get; set; }
    }

    public class WeeklyScheduleDay
    {
        public DayOfWeekShort Day { get; set; }
        public string DayName { get; set; } = string.Empty;
        public List<TimetableEntryViewModel> Classes { get; set; } = new();
    }

    public class MonthlyCalendarDay
    {
        public DateTime Date { get; set; }
        public int Day { get; set; }
        public bool IsCurrentMonth { get; set; }
        public bool IsToday { get; set; }
        public List<TimetableEntryViewModel> Classes { get; set; } = new();
        public int ClassCount { get; set; }
    }

    public class TimetableEntryViewModel
    {
        public Guid Id { get; set; }
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
        public string Day { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
    }

    public class ClassDetailsViewModel
    {
        public Guid TimetableEntryId { get; set; }
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string Day { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Duration { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
        public string TeacherEmail { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Prerequisites { get; set; } = string.Empty;
    }

    public class RoomDetailsViewModel
    {
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string Building { get; set; } = string.Empty;
        public int Floor { get; set; }
        public int Capacity { get; set; }
        public string Type { get; set; } = string.Empty;
        public List<string> Equipment { get; set; } = new();
        public string Location { get; set; } = string.Empty;
    }

    public class PersonalEventViewModel
    {
        [Required]
        [MaxLength(128)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(512)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        public string Priority { get; set; } = "Normal";
    }
}