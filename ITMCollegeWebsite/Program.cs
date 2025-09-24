using Microsoft.AspNetCore.RateLimiting;
using ITMCollegeWebsite.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using ITMCollegeWebsite.Models;
using Microsoft.AspNetCore.Identity;
var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<ITMCollegeWebsite.Data.AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Identity
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;

    // User settings
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Configuration settings
builder.Services.Configure<ContactSettings>(builder.Configuration.GetSection("ContactSettings"));
builder.Services.Configure<SocialMediaSettings>(builder.Configuration.GetSection("SocialMediaSettings"));
builder.Services.Configure<LegalPagesSettings>(builder.Configuration.GetSection("LegalPagesSettings"));
builder.Services.Configure<StudentServicesSettings>(builder.Configuration.GetSection("StudentServicesSettings"));

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Session services
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// Basic rate limiting for status checks (per-IP concurrency placeholder)
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "global",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});
builder.Services.AddScoped<ITMCollegeWebsite.Services.IEmailService, ITMCollegeWebsite.Services.EmailService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IEmailTemplateService, ITMCollegeWebsite.Services.EmailTemplateService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IReportService, ITMCollegeWebsite.Services.ReportService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IOtpRateLimitService, ITMCollegeWebsite.Services.OtpRateLimitService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IFeedbackService, ITMCollegeWebsite.Services.FeedbackService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IPaymentService, ITMCollegeWebsite.Services.PaymentService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IClassAssignmentService, ITMCollegeWebsite.Services.ClassAssignmentService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IStudentAccountService, ITMCollegeWebsite.Services.StudentAccountService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IAiContentService, ITMCollegeWebsite.Services.AiContentService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IFileUploadService, ITMCollegeWebsite.Services.FileUploadService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IImageUploadService, ITMCollegeWebsite.Services.ImageUploadService>();
builder.Services.AddScoped<ITMCollegeWebsite.Services.IImageDownloadService, ITMCollegeWebsite.Services.ImageDownloadService>();
builder.Services.AddHttpClient<ITMCollegeWebsite.Services.ImageDownloadService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseSession();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Areas routing first (higher priority)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// Default routing (for controllers without area)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Debug: Log all routes
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation($"🔍 Request: {context.Request.Method} {context.Request.Path}");
    await next();
});

// Initialize database and seed with comprehensive data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var imageDownloadService = scope.ServiceProvider.GetRequiredService<ITMCollegeWebsite.Services.IImageDownloadService>();

    await DbInitializer.InitializeAsync(db, logger, userManager, roleManager, imageDownloadService);

    // Ensure requested admin user exists
    var adminEmail = "pkbang.dev@gmail.com";
    var adminPassword = "ITMAdmin123!";
    var adminRoleName = UserRole.Admin.ToString();

    if (!await roleManager.RoleExistsAsync(adminRoleName))
    {
        await roleManager.CreateAsync(new IdentityRole(adminRoleName));
    }

    var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
    if (existingAdmin == null)
    {
        var newAdmin = new User
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            Role = UserRole.Admin,
            FirstName = "ITM",
            LastName = "Admin",
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(newAdmin, adminPassword);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(newAdmin, adminRoleName);
            logger.LogInformation("Seeded admin user {Email}", adminEmail);
        }
        else
        {
            logger.LogWarning("Failed to seed admin user {Email}: {Errors}", adminEmail, string.Join(", ", createResult.Errors.Select(e => e.Description)));
        }
    }
}

app.Run();
