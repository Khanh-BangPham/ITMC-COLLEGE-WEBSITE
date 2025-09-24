using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace ITMCollegeWebsite.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new ViewModels.LoginViewModel());
        }

        [HttpGet]
        public async Task<IActionResult> TestAdmin()
        {
            var user = await _userManager.FindByEmailAsync("admin@itmcollege.edu");
            if (user == null)
            {
                return Json(new { exists = false, message = "Admin user not found" });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var isEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user);
            
            return Json(new 
            { 
                exists = true, 
                userName = user.UserName,
                email = user.Email,
                role = user.Role.ToString(),
                isActive = user.IsActive,
                isEmailConfirmed = isEmailConfirmed,
                roles = roles
            });
        }

        [HttpPost]
        public async Task<IActionResult> TestLogin(string email, string password)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                var checkPassword = await _userManager.CheckPasswordAsync(user, password);
                return Json(new { 
                    success = true, 
                    userExists = true,
                    passwordCorrect = checkPassword,
                    isActive = user.IsActive,
                    isEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user)
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(ViewModels.LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Debug ModelState
            _logger.LogInformation($"🔍 ModelState.IsValid: {ModelState.IsValid}");
            _logger.LogInformation($"📝 Model - Email: '{model.Email}', Password: '{(string.IsNullOrEmpty(model.Password) ? "EMPTY" : "***HAS_VALUE***")}'");
            
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("❌ ModelState validation failed:");
                foreach (var error in ModelState)
                {
                    _logger.LogWarning($"  Field: {error.Key}, Errors: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                }
                return View(model);
            }

            try
            {
                _logger.LogInformation($"🔍 Login attempt for email: {model.Email}");
                
                // Find user by email first
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    _logger.LogWarning($"❌ User not found for email: {model.Email}");
                    ModelState.AddModelError(string.Empty, "Invalid email or password.");
                    return View(model);
                }

                _logger.LogInformation($"✅ User found: {user.Email}, IsActive: {user.IsActive}, Role: {user.Role}");

                // Ensure ASP.NET Identity role membership aligns with user's Role enum
                var roleName = user.Role.ToString();
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    _logger.LogInformation($"🔧 Creating missing role: {roleName}");
                    await _roleManager.CreateAsync(new IdentityRole(roleName));
                }

                if (!await _userManager.IsInRoleAsync(user, roleName))
                {
                    _logger.LogInformation($"➕ Adding user {user.Email} to role {roleName}");
                    await _userManager.AddToRoleAsync(user, roleName);
                }

                // Check if user is confirmed (if you have email confirmation)
                if (!await _userManager.IsEmailConfirmedAsync(user))
                {
                    // For now, we'll auto-confirm
                    await _userManager.ConfirmEmailAsync(user, await _userManager.GenerateEmailConfirmationTokenAsync(user));
                }

                // Sign in the user using the found user object to avoid username/email mismatch
                _logger.LogInformation($"🔐 Attempting password sign in for user: {user.UserName ?? user.Email}");
                var result = await _signInManager.CheckPasswordSignInAsync(
                    user,
                    model.Password,
                    lockoutOnFailure: false);

                _logger.LogInformation($"🔑 SignIn result - Succeeded: {result.Succeeded}, IsLockedOut: {result.IsLockedOut}, IsNotAllowed: {result.IsNotAllowed}, RequiresTwoFactor: {result.RequiresTwoFactor}");

                if (result.Succeeded)
                {
                    _logger.LogInformation($"User {user.Email} logged in successfully.");
                    await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);

                    // Redirect based on user role
                    switch (user.Role)
                    {
                        case UserRole.Admin:
                            return RedirectToAction("Index", "Home", new { area = "Admin" });
                        case UserRole.Student:
                            return RedirectToAction("Index", "Dashboard", new { area = "Student" });
                        default:
                            return LocalRedirect(returnUrl ?? "/");
                    }
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning($"User {user.Email} account is locked out.");
                    ModelState.AddModelError(string.Empty, "Account is locked out. Please try again later.");
                    return View(model);
                }

                if (result.IsNotAllowed)
                {
                    _logger.LogWarning($"User {user.Email} is not allowed to sign in.");
                    ModelState.AddModelError(string.Empty, "Account is not allowed to sign in.");
                    return View(model);
                }

                if (result.RequiresTwoFactor)
                {
                    return RedirectToAction("TwoFactorAuthentication", new { returnUrl });
                }

                // If we got this far, something failed
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login attempt for {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "An error occurred during login. Please try again.");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new User
                {
                    UserName = model.Email,
                    Email = model.Email,
                    Role = UserRole.Student,
                    StudentId = model.StudentId
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");

                    // Ensure Student role exists and assign to user
                    var roleName = UserRole.Student.ToString();
                    if (!await _roleManager.RoleExistsAsync(roleName))
                    {
                        await _roleManager.CreateAsync(new IdentityRole(roleName));
                    }
                    await _userManager.AddToRoleAsync(user, roleName);

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Dashboard", new { area = "Student" });
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            
            // Clear any additional session data if needed
            HttpContext.Session.Clear();
            
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogoutPost()
        {
            _logger.LogInformation("🔵 Root LogoutPost called!");
            
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            
            // Clear any additional session data if needed
            HttpContext.Session.Clear();
            
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult LogoutTest()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Lockout()
        {
            return View();
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ModelState.AddModelError(string.Empty, "Email is required.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToAction(nameof(ForgotPasswordConfirmation));
            }

            // In a real application, you would send an email with a reset link
            // For now, we'll just redirect to a confirmation page
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }
    }
}