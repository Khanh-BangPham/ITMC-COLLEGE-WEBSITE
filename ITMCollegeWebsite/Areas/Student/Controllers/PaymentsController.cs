using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Utilities;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student")]
    public class PaymentsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(AppDbContext db, UserManager<User> userManager, ILogger<PaymentsController> logger)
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

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission.CourseCode);

                var payments = await _db.Payments
                    .Where(p => p.StudentId == currentUser.StudentId)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code))
                    .AsNoTracking()
                    .ToListAsync();

                // Calculate outstanding amounts
                var courseFee = course?.Fee ?? 0;
                var additionalFees = subjects.Sum(s => s.AdditionalFee);
                var totalRequired = courseFee + additionalFees;
                var totalPaid = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
                var totalOutstanding = totalRequired - totalPaid;

                // Generate payment summary
                var paymentSummary = new StudentPaymentSummaryViewModel
                {
                    StudentId = currentUser.StudentId,
                    StudentName = $"{admission.FirstName} {admission.LastName}",
                    CourseName = course?.Name ?? admission.CourseCode,
                    TotalRequired = totalRequired,
                    TotalPaid = totalPaid,
                    TotalOutstanding = Math.Max(0, totalOutstanding),
                    RecentPayments = payments.Take(5).Select(p => new PaymentHistoryViewModel
                    {
                        Id = p.Id.ToString(),
                        OrderId = p.OrderId ?? "",
                        Amount = p.Amount,
                        Currency = p.Currency,
                        Status = p.Status.ToString(),
                        PaymentDate = p.CompletedAtUtc ?? p.CreatedAtUtc,
                        Description = GetPaymentDescription(p.Amount, course?.Name),
                        Method = "Online Payment"
                    }).ToList(),
                    PendingPayments = totalOutstanding > 0 ? new List<OutstandingPaymentViewModel>
                    {
                        new OutstandingPaymentViewModel
                        {
                            Id = 1,
                            Description = $"Outstanding fees for {course?.Name ?? admission.CourseCode}",
                            Amount = totalOutstanding,
                            DueDate = DateTime.UtcNow.AddDays(30),
                            Type = "Course Fee"
                        }
                    } : new List<OutstandingPaymentViewModel>()
                };

                return View(paymentSummary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment summary");
                TempData["Error"] = "Unable to load payment information.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        public async Task<IActionResult> Outstanding()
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

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission.CourseCode);

                var payments = await _db.Payments
                    .Where(p => p.StudentId == currentUser.StudentId && p.Status == PaymentStatus.Completed)
                    .AsNoTracking()
                    .ToListAsync();

                var enrolledSubjects = await _db.AdmissionSubjects
                    .Where(s => s.StudentId == currentUser.StudentId)
                    .AsNoTracking()
                    .ToListAsync();

                var subjects = await _db.Subjects
                    .Where(s => enrolledSubjects.Select(es => es.SubjectCode).Contains(s.Code))
                    .AsNoTracking()
                    .ToListAsync();

                // Calculate outstanding fees
                var outstandingItems = new List<OutstandingPaymentViewModel>();

                var courseFee = course?.Fee ?? 0;
                var totalPaid = payments.Sum(p => p.Amount);

                // Course fee outstanding
                if (courseFee > totalPaid)
                {
                    outstandingItems.Add(new OutstandingPaymentViewModel
                    {
                        Id = 1,
                        Description = $"Course Fee - {course?.Name ?? admission.CourseCode}",
                        Amount = Math.Min(courseFee, courseFee - totalPaid),
                        DueDate = DateTime.UtcNow.AddDays(30),
                        Type = "Course Fee",
                        Priority = "High"
                    });
                }

                // Additional subject fees
                var subjectFeesOwed = subjects.Sum(s => s.AdditionalFee);
                var courseFeesCovered = Math.Max(0, totalPaid - courseFee);

                if (subjectFeesOwed > courseFeesCovered)
                {
                    foreach (var subject in subjects.Where(s => s.AdditionalFee > 0))
                    {
                        outstandingItems.Add(new OutstandingPaymentViewModel
                        {
                            Id = outstandingItems.Count + 1,
                            Description = $"Additional Fee - {subject.Name}",
                            Amount = subject.AdditionalFee,
                            DueDate = DateTime.UtcNow.AddDays(14),
                            Type = "Subject Fee",
                            Priority = "Medium"
                        });
                    }
                }

                // Simulate library and other fees
                if (totalPaid < courseFee + subjectFeesOwed + 500) // Assuming $500 in misc fees
                {
                    outstandingItems.Add(new OutstandingPaymentViewModel
                    {
                        Id = outstandingItems.Count + 1,
                        Description = "Library and Facility Fees",
                        Amount = 250,
                        DueDate = DateTime.UtcNow.AddDays(21),
                        Type = "Facility Fee",
                        Priority = "Low"
                    });

                    outstandingItems.Add(new OutstandingPaymentViewModel
                    {
                        Id = outstandingItems.Count + 1,
                        Description = "Technology and Lab Access Fee",
                        Amount = 250,
                        DueDate = DateTime.UtcNow.AddDays(21),
                        Type = "Technology Fee",
                        Priority = "Medium"
                    });
                }

                var model = new OutstandingPaymentsViewModel
                {
                    StudentId = currentUser.StudentId,
                    OutstandingPayments = outstandingItems,
                    TotalOutstanding = outstandingItems.Sum(o => o.Amount),
                    OverdueCount = outstandingItems.Count(o => o.DueDate < DateTime.UtcNow),
                    NextDueDate = outstandingItems.Where(o => o.DueDate >= DateTime.UtcNow)
                                                .OrderBy(o => o.DueDate)
                                                .FirstOrDefault()?.DueDate
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading outstanding payments");
                TempData["Error"] = "Unable to load outstanding payments.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> History()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var payments = await _db.Payments
                    .Where(p => p.StudentId == currentUser.StudentId)
                    .OrderByDescending(p => p.CreatedAtUtc)
                    .AsNoTracking()
                    .ToListAsync();

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => _db.Admissions.Any(a => a.StudentId == currentUser.StudentId && a.CourseCode == c.Code));

                var paymentHistory = payments.Select(p => new PaymentHistoryViewModel
                {
                    Id = p.Id.ToString(),
                    OrderId = p.OrderId ?? "",
                    Amount = p.Amount,
                    Currency = p.Currency,
                    Status = p.Status.ToString(),
                    PaymentDate = p.CompletedAtUtc ?? p.CreatedAtUtc,
                    Description = GetPaymentDescription(p.Amount, course?.Name),
                    Method = "Online Payment",
                    TransactionId = p.CaptureId ?? p.OrderId ?? ""
                }).ToList();

                var model = new PaymentHistoryOverviewViewModel
                {
                    StudentId = currentUser.StudentId,
                    Payments = paymentHistory,
                    TotalPaid = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount),
                    TotalTransactions = payments.Count,
                    SuccessfulPayments = payments.Count(p => p.Status == PaymentStatus.Completed),
                    PendingPayments = payments.Count(p => p.Status == PaymentStatus.Pending)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment history");
                TempData["Error"] = "Unable to load payment history.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> MakePayment(int feeId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd fetch the specific fee details
                var model = new MakePaymentViewModel
                {
                    FeeId = feeId,
                    StudentId = currentUser.StudentId,
                    Description = "Course Fee Payment",
                    Amount = 1000.00m,
                    Currency = "USD",
                    DueDate = DateTime.UtcNow.AddDays(30),
                    PaymentMethods = new List<PaymentMethodOption>
                    {
                        new PaymentMethodOption { Id = "paypal", Name = "PayPal", IsAvailable = true },
                        new PaymentMethodOption { Id = "card", Name = "Credit/Debit Card", IsAvailable = true },
                        new PaymentMethodOption { Id = "bank", Name = "Bank Transfer", IsAvailable = true }
                    }
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment form");
                TempData["Error"] = "Unable to load payment form.";
                return RedirectToAction(nameof(Outstanding));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(MakePaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("MakePayment", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Create payment record
                var payment = new Payment
                {
                    StudentId = currentUser.StudentId,
                    Amount = model.Amount,
                    Currency = model.Currency,
                    Status = PaymentStatus.Pending,
                    OrderId = $"ORD_{DateTime.UtcNow:yyyyMMdd}_{Guid.NewGuid().ToString("N")[..8]}",
                    CreatedAtUtc = DateTime.UtcNow
                };

                _db.Payments.Add(payment);
                await _db.SaveChangesAsync();

                // In a real implementation, you'd integrate with payment gateway
                // For simulation, we'll mark it as completed
                payment.Status = PaymentStatus.Completed;
                payment.CompletedAtUtc = DateTime.UtcNow;
                payment.CaptureId = $"CAP_{Guid.NewGuid().ToString("N")[..12]}";
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Payment of {model.Currency} {model.Amount:F2} processed successfully.";
                return RedirectToAction(nameof(Receipt), new { paymentId = payment.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment");
                TempData["Error"] = "Payment processing failed. Please try again.";
                return View("MakePayment", model);
            }
        }

        public async Task<IActionResult> Receipt(Guid paymentId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                var payment = await _db.Payments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == paymentId && p.StudentId == currentUser.StudentId);

                if (payment == null)
                {
                    return NotFound();
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                var course = await _db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == admission!.CourseCode);

                var model = new PaymentReceiptViewModel
                {
                    PaymentId = payment.Id.ToString(),
                    OrderId = payment.OrderId ?? "",
                    TransactionId = payment.CaptureId ?? "",
                    StudentId = currentUser.StudentId,
                    StudentName = admission != null ? $"{admission.FirstName} {admission.LastName}" : "",
                    CourseName = course?.Name ?? admission?.CourseCode ?? "",
                    Amount = payment.Amount,
                    Currency = payment.Currency,
                    PaymentDate = payment.CompletedAtUtc ?? payment.CreatedAtUtc,
                    Status = payment.Status.ToString(),
                    PaymentMethod = "Online Payment",
                    Description = GetPaymentDescription(payment.Amount, course?.Name)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment receipt");
                TempData["Error"] = "Unable to load payment receipt.";
                return RedirectToAction(nameof(History));
            }
        }

        public async Task<IActionResult> DownloadReceipt(Guid paymentId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return NotFound();
                }

                var payment = await _db.Payments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == paymentId && p.StudentId == currentUser.StudentId);

                if (payment == null)
                {
                    return NotFound();
                }

                var admission = await _db.Admissions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.StudentId == currentUser.StudentId);

                // Generate receipt content
                var receiptContent = $@"
PAYMENT RECEIPT
ITM College

Receipt #: {payment.OrderId}
Transaction ID: {payment.CaptureId}
Date: {payment.CompletedAtUtc:MMMM dd, yyyy HH:mm}

Student Information:
Student ID: {currentUser.StudentId}
Name: {admission?.FirstName} {admission?.LastName}

Payment Details:
Amount: {payment.Currency} {payment.Amount:F2}
Status: {payment.Status}
Payment Method: Online Payment
Description: {GetPaymentDescription(payment.Amount, "")}

Thank you for your payment!
";

                var pdf = PdfGenerator.GenerateSimplePdf("Payment Receipt", receiptContent);
                return File(pdf, "application/pdf", $"Receipt_{payment.OrderId}_{DateTime.UtcNow:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating receipt PDF");
                return NotFound();
            }
        }

        public async Task<IActionResult> PaymentPlan()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // Simulate payment plan data
                var model = new PaymentPlanViewModel
                {
                    StudentId = currentUser.StudentId,
                    HasActivePlan = false,
                    AvailablePlans = new List<PaymentPlanOption>
                    {
                        new PaymentPlanOption
                        {
                            Id = 1,
                            Name = "Monthly Payment Plan",
                            Description = "Pay your fees in monthly installments",
                            Duration = 12,
                            InstallmentAmount = 250,
                            TotalAmount = 3000,
                            SetupFee = 50
                        },
                        new PaymentPlanOption
                        {
                            Id = 2,
                            Name = "Semester Payment Plan",
                            Description = "Pay twice per semester",
                            Duration = 6,
                            InstallmentAmount = 500,
                            TotalAmount = 3000,
                            SetupFee = 25
                        }
                    }
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment plan options");
                TempData["Error"] = "Unable to load payment plan options.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetupPaymentPlan(PaymentPlanSetupViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check your input.";
                return RedirectToAction(nameof(PaymentPlan));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd save the payment plan to the database
                _logger.LogInformation("Payment plan setup for student {StudentId}, Plan ID {PlanId}",
                    currentUser.StudentId, model.PlanId);

                TempData["Success"] = "Payment plan setup successfully. You will receive confirmation via email.";
                return RedirectToAction(nameof(PaymentPlan));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting up payment plan");
                TempData["Error"] = "Failed to setup payment plan.";
                return RedirectToAction(nameof(PaymentPlan));
            }
        }

        public IActionResult Methods()
        {
            var model = new PaymentMethodsViewModel
            {
                SavedMethods = new List<SavedPaymentMethodViewModel>
                {
                    new SavedPaymentMethodViewModel
                    {
                        Id = 1,
                        Type = "Credit Card",
                        LastFour = "1234",
                        ExpiryMonth = 12,
                        ExpiryYear = 2025,
                        IsDefault = true,
                        CardBrand = "Visa"
                    }
                },
                AvailableMethods = new List<string> { "Credit Card", "Debit Card", "PayPal", "Bank Transfer" }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPaymentMethod(AddPaymentMethodViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check your input.";
                return RedirectToAction(nameof(Methods));
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd save payment method securely
                _logger.LogInformation("Payment method added for student {StudentId}", currentUser.StudentId);

                TempData["Success"] = "Payment method added successfully.";
                return RedirectToAction(nameof(Methods));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding payment method");
                TempData["Error"] = "Failed to add payment method.";
                return RedirectToAction(nameof(Methods));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePaymentMethod(int methodId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd remove the payment method from database
                _logger.LogInformation("Payment method {MethodId} removed for student {StudentId}",
                    methodId, currentUser.StudentId);

                TempData["Success"] = "Payment method removed successfully.";
                return RedirectToAction(nameof(Methods));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing payment method");
                TempData["Error"] = "Failed to remove payment method.";
                return RedirectToAction(nameof(Methods));
            }
        }

        public IActionResult AutoPay()
        {
            var model = new AutoPayViewModel
            {
                IsEnabled = false,
                PaymentMethodId = 0,
                AvailablePaymentMethods = new List<SavedPaymentMethodViewModel>
                {
                    new SavedPaymentMethodViewModel
                    {
                        Id = 1,
                        Type = "Credit Card",
                        LastFour = "1234",
                        CardBrand = "Visa"
                    }
                }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetupAutoPay(AutoPayViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.StudentId == null)
                {
                    return RedirectToAction("Index", "Dashboard");
                }

                // In a real implementation, you'd save autopay settings to database
                _logger.LogInformation("AutoPay {Status} for student {StudentId}",
                    model.IsEnabled ? "enabled" : "disabled", currentUser.StudentId);

                TempData["Success"] = $"AutoPay {(model.IsEnabled ? "enabled" : "disabled")} successfully.";
                return RedirectToAction(nameof(AutoPay));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating AutoPay settings");
                TempData["Error"] = "Failed to update AutoPay settings.";
                return View(model);
            }
        }

        // Helper methods
        private string GetPaymentDescription(decimal amount, string? courseName)
        {
            if (amount >= 1000)
                return $"Course Fee Payment - {courseName ?? "Course"}";
            else if (amount >= 100)
                return $"Subject Fee - {courseName ?? "Course"}";
            else
                return "Miscellaneous Fee";
        }
    }

    // ViewModels for PaymentsController
    public class StudentPaymentSummaryViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public decimal TotalRequired { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalOutstanding { get; set; }
        public List<PaymentHistoryViewModel> RecentPayments { get; set; } = new();
        public List<OutstandingPaymentViewModel> PendingPayments { get; set; } = new();
    }

    public class PaymentHistoryViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string OrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
    }

    public class OutstandingPaymentViewModel
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium";
        public bool IsOverdue => DueDate < DateTime.UtcNow;
    }

    public class OutstandingPaymentsViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public List<OutstandingPaymentViewModel> OutstandingPayments { get; set; } = new();
        public decimal TotalOutstanding { get; set; }
        public int OverdueCount { get; set; }
        public DateTime? NextDueDate { get; set; }
    }

    public class PaymentHistoryOverviewViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public List<PaymentHistoryViewModel> Payments { get; set; } = new();
        public decimal TotalPaid { get; set; }
        public int TotalTransactions { get; set; }
        public int SuccessfulPayments { get; set; }
        public int PendingPayments { get; set; }
    }

    public class MakePaymentViewModel
    {
        public int FeeId { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 50000)]
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "USD";
        public DateTime DueDate { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = string.Empty;

        public List<PaymentMethodOption> PaymentMethods { get; set; } = new();
    }

    public class PaymentMethodOption
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }

    public class PaymentReceiptViewModel
    {
        public string PaymentId { get; set; } = string.Empty;
        public string OrderId { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class PaymentPlanViewModel
    {
        public string StudentId { get; set; } = string.Empty;
        public bool HasActivePlan { get; set; }
        public List<PaymentPlanOption> AvailablePlans { get; set; } = new();
        public PaymentPlanDetails? CurrentPlan { get; set; }
    }

    public class PaymentPlanOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Duration { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal SetupFee { get; set; }
    }

    public class PaymentPlanDetails
    {
        public int PlanId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal InstallmentAmount { get; set; }
        public DateTime NextPaymentDate { get; set; }
        public int RemainingPayments { get; set; }
    }

    public class PaymentPlanSetupViewModel
    {
        [Required]
        public int PlanId { get; set; }

        [Required]
        public int PaymentMethodId { get; set; }

        public DateTime StartDate { get; set; } = DateTime.UtcNow.AddDays(7);
    }

    public class PaymentMethodsViewModel
    {
        public List<SavedPaymentMethodViewModel> SavedMethods { get; set; } = new();
        public List<string> AvailableMethods { get; set; } = new();
    }

    public class SavedPaymentMethodViewModel
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string LastFour { get; set; } = string.Empty;
        public int ExpiryMonth { get; set; }
        public int ExpiryYear { get; set; }
        public bool IsDefault { get; set; }
        public string CardBrand { get; set; } = string.Empty;
    }

    public class AddPaymentMethodViewModel
    {
        [Required]
        public string Type { get; set; } = string.Empty;

        [Required]
        [CreditCard]
        public string CardNumber { get; set; } = string.Empty;

        [Required]
        [Range(1, 12)]
        public int ExpiryMonth { get; set; }

        [Required]
        [Range(2024, 2035)]
        public int ExpiryYear { get; set; }

        [Required]
        [StringLength(4, MinimumLength = 3)]
        public string CVV { get; set; } = string.Empty;

        [Required]
        public string CardHolderName { get; set; } = string.Empty;

        public bool SetAsDefault { get; set; }
    }

    public class AutoPayViewModel
    {
        public bool IsEnabled { get; set; }

        [Required]
        public int PaymentMethodId { get; set; }

        public List<SavedPaymentMethodViewModel> AvailablePaymentMethods { get; set; } = new();
    }
}