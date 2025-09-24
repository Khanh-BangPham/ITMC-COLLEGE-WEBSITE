using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace ITMCollegeWebsite.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(AppDbContext db, UserManager<User> userManager, SignInManager<User> signInManager, ILogger<AccountController> logger)
        {
            _db = db;
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }
        public async Task<IActionResult> Profile()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var profile = new AdminProfileViewModel
                {
                    Id = currentUser.Id,
                    FirstName = currentUser.FirstName,
                    LastName = currentUser.LastName,
                    Email = currentUser.Email,
                    PhoneNumber = currentUser.PhoneNumber,
                    CreatedDate = currentUser.CreatedAtUtc,
                    LastLoginDate = currentUser.LastLoginAtUtc
                };

                return View(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin profile");
                ViewBag.ErrorMessage = "Unable to load profile.";
                return View(new AdminProfileViewModel());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(AdminProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Profile", model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                currentUser.FirstName = model.FirstName;
                currentUser.LastName = model.LastName;
                currentUser.PhoneNumber = model.PhoneNumber;
                currentUser.UpdatedAtUtc = DateTime.UtcNow;

                var result = await _userManager.UpdateAsync(currentUser);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Profile updated successfully.";
                }
                else
                {
                    ModelState.AddModelError("", "Failed to update profile.");
                    return View("Profile", model);
                }

                return Redirect("/Admin/Account/Profile");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating admin profile");
                TempData["ErrorMessage"] = "Failed to update profile.";
                return Redirect("/Admin/Account/Profile");
            }
        }

        public IActionResult Settings()
        {
            var settings = new AdminSettingsViewModel
            {
                EmailNotifications = true,
                SmsNotifications = false,
                RefreshInterval = 30,
                DefaultPageSize = 20,
                Theme = "light",
                Language = "en"
            };

            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(AdminSettingsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Settings", model);
            }

            try
            {
                // In a real implementation, you would save settings to database or user preferences
                _logger.LogInformation("Admin settings updated");
                TempData["SuccessMessage"] = "Settings updated successfully.";
                return Redirect("/Admin/Account/Settings");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating admin settings");
                TempData["ErrorMessage"] = "Failed to update settings.";
                return View("Settings", model);
            }
        }

        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) return Challenge();

                var result = await _userManager.ChangePasswordAsync(currentUser, model.CurrentPassword, model.NewPassword);
                if (result.Succeeded)
                {
                    _logger.LogInformation("Admin {UserId} changed password successfully", currentUser.Id);
                    TempData["SuccessMessage"] = "Password changed successfully.";
                    return Redirect("/Admin/Account/Profile");
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing admin password");
                ModelState.AddModelError("", "Failed to change password.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("Admin user logged out.");
            
            // Clear any additional session data if needed
            HttpContext.Session.Clear();
            
            return RedirectToAction("Index", "Home", new { area = "" });
        }

        public IActionResult Debug()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogoutPost()
        {
            _logger.LogInformation("🔴 Admin LogoutPost called!");
            
            await _signInManager.SignOutAsync();
            _logger.LogInformation("Admin user logged out.");
            
            // Clear any additional session data if needed
            HttpContext.Session.Clear();
            
            return RedirectToAction("Index", "Home", new { area = "" });
        }
    }
}