using ITMCollegeWebsite.Models;
using ITMCollegeWebsite.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace ITMCollegeWebsite.Data
{
    public static class DbInitializer
    {
        private static readonly Random _random = new Random();

        public static async Task InitializeAsync(
            AppDbContext context,
            ILogger logger,
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager,
            IImageDownloadService imageDownloadService)
        {
            try
            {
                logger.LogInformation("=== STARTING COMPREHENSIVE DATABASE SEEDING ===");
                await context.Database.MigrateAsync();

                // 1. Seed Roles
                await SeedRolesAsync(roleManager, logger);

                // 2. Seed Admin User
                await SeedAdminUserAsync(userManager, context, logger);

                // 3. Seed Departments (Enhanced)
                await SeedDepartmentsAsync(context, logger);

                // 4. Seed Sessions
                await SeedSessionsAsync(context, logger);

                // 5. Seed Courses (Enhanced with images)
                await SeedCoursesAsync(context, imageDownloadService, logger);

                // 5. Seed Subjects (Enhanced)
                await SeedSubjectsAsync(context, logger);

                // 6. Seed Faculty (Enhanced with photos)
                await SeedFacultyAsync(context, imageDownloadService, logger);

                // 7. Seed Class Sections and Timetables
                await SeedClassSectionsAsync(context, logger);

                // 8. Seed Content (Events, Achievements, Facilities)
                await SeedContentAsync(context, imageDownloadService, logger);

                // 9. Seed Sample Students and Admissions
                await SeedStudentsAndAdmissionsAsync(context, userManager, logger);

                // 10. Seed Merit List
                await SeedMeritListAsync(context, logger);

                // 11. Seed Sample Payments
                await SeedPaymentsAsync(context, logger);

                // 12. Seed Sample Feedback
                await SeedFeedbackAsync(context, logger);

                // 13. Seed Email Templates
                await SeedEmailTemplatesAsync(context, logger);

                // 14. Seed Email Logs
                await SeedEmailLogsAsync(context, logger);

                // 15. Seed Report Categories
                await SeedReportCategories(context, logger);

                // 16. Seed Sample Reports
                await SeedReports(context, logger);

                logger.LogInformation("=== DATABASE SEEDING COMPLETED SUCCESSFULLY! ===");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ERROR OCCURRED DURING DATABASE SEEDING");
                throw;
            }
        }

        #region Role Management
        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
        {
            logger.LogInformation("🔐 Seeding roles...");
            var roles = new[] { "Admin", "Student", "Faculty" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                    logger.LogInformation("✅ Created role: {Role}", role);
                }
                else
                {
                    logger.LogInformation("⏭️ Role already exists: {Role}", role);
                }
            }
        }
        #endregion

        #region Admin User
        private static async Task SeedAdminUserAsync(UserManager<User> userManager, AppDbContext context, ILogger logger)
        {
            logger.LogInformation("👤 Seeding admin user...");
            var existingAdmin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@itmcollege.edu");

            if (existingAdmin == null)
            {
                var adminUser = new User
                {
                    UserName = "admin@itmcollege.edu",
                    Email = "admin@itmcollege.edu",
                    Role = UserRole.Admin,
                    IsActive = true,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, "ITMAdmin@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                    logger.LogInformation("✅ Seeded admin user successfully");
                }
                else
                {
                    logger.LogError("❌ Failed to create admin user: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
            else
            {
                // Ensure existing admin has correct role
                if (!await userManager.IsInRoleAsync(existingAdmin, "Admin"))
                {
                    await userManager.AddToRoleAsync(existingAdmin, "Admin");
                    logger.LogInformation("✅ Added Admin role to existing user");
                }
                else
                {
                    logger.LogInformation("⏭️ Admin user already exists with correct role");
                }
            }
        }
        #endregion

        #region Departments
        private static async Task SeedDepartmentsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.Departments.AnyAsync())
            {
                logger.LogInformation("🏛️ Seeding departments...");
                var departments = new[]
                {
                    new Department
                    {
                        Code = "CS",
                        Name = "Computer Science & Information Technology",
                        Description = "Leading the digital transformation with cutting-edge computer science education, covering software engineering, AI, cybersecurity, and data science."
                    },
                    new Department
                    {
                        Code = "ENG",
                        Name = "Engineering",
                        Description = "Comprehensive engineering programs including mechanical, electrical, civil, and chemical engineering with modern laboratory facilities."
                    },
                    new Department
                    {
                        Code = "BBA",
                        Name = "Business Administration",
                        Description = "Developing future business leaders with programs in management, marketing, finance, and entrepreneurship."
                    },
                    new Department
                    {
                        Code = "MATH",
                        Name = "Mathematics & Statistics",
                        Description = "Pure and applied mathematics, statistics, and mathematical modeling for scientific and industrial applications."
                    },
                    new Department
                    {
                        Code = "PHY",
                        Name = "Physics",
                        Description = "Fundamental and applied physics with specializations in theoretical physics, materials science, and electronics."
                    },
                    new Department
                    {
                        Code = "CHEM",
                        Name = "Chemistry",
                        Description = "Comprehensive chemistry education covering organic, inorganic, physical, and analytical chemistry with modern research facilities."
                    },
                    new Department
                    {
                        Code = "BIO",
                        Name = "Biology & Life Sciences",
                        Description = "Modern biological sciences including biotechnology, microbiology, genetics, and environmental science."
                    },
                    new Department
                    {
                        Code = "ECO",
                        Name = "Economics",
                        Description = "Economic theory and practice with emphasis on development economics, international trade, and economic policy analysis."
                    }
                };

                await context.Departments.AddRangeAsync(departments);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} departments", departments.Length);
            }
            else
            {
                logger.LogInformation("⏭️ Departments already exist, skipping...");
            }
        }
        #endregion

        #region Sessions
        private static async Task SeedSessionsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.Sessions.AnyAsync())
            {
                logger.LogInformation("📅 Seeding sessions...");
                var sessions = new[]
                {
                    new Session
                    {
                        Name = "Spring 2024",
                        Code = "SPR24",
                        StartDate = new DateTime(2024, 1, 15),
                        EndDate = new DateTime(2024, 5, 15),
                        IsActive = true
                    },
                    new Session
                    {
                        Name = "Fall 2024",
                        Code = "FALL24",
                        StartDate = new DateTime(2024, 8, 15),
                        EndDate = new DateTime(2024, 12, 15),
                        IsActive = true
                    },
                    new Session
                    {
                        Name = "Spring 2025",
                        Code = "SPR25",
                        StartDate = new DateTime(2025, 1, 15),
                        EndDate = new DateTime(2025, 5, 15),
                        IsActive = true
                    },
                    new Session
                    {
                        Name = "Fall 2025",
                        Code = "FALL25",
                        StartDate = new DateTime(2025, 8, 15),
                        EndDate = new DateTime(2025, 12, 15),
                        IsActive = false
                    },
                    new Session
                    {
                        Name = "Spring 2026",
                        Code = "SPR26",
                        StartDate = new DateTime(2026, 1, 15),
                        EndDate = new DateTime(2026, 5, 15),
                        IsActive = false
                    }
                };

                await context.Sessions.AddRangeAsync(sessions);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} sessions", sessions.Length);
            }
            else
            {
                logger.LogInformation("⏭️ Sessions already exist, skipping...");
            }
        }
        #endregion

        #region Courses
        private static async Task SeedCoursesAsync(AppDbContext context, IImageDownloadService imageDownloadService, ILogger logger)
        {
            if (!await context.Courses.AnyAsync())
            {
                logger.LogInformation("📚 Seeding courses with images...");
                var depLookup = await context.Departments.ToDictionaryAsync(d => d.Code, d => d.Id);

                var courseImageUrls = new Dictionary<string, string>
                {
                    ["BSC-CS"] = "https://images.unsplash.com/photo-1517077304055-6e89abbf09b0?w=800",
                    ["BSC-IT"] = "https://images.unsplash.com/photo-1518709268805-4e9042af2176?w=800",
                    ["BSC-ENG"] = "https://images.unsplash.com/photo-1581092795360-fd1ca04f0952?w=800",
                    ["BBA-MGMT"] = "https://images.unsplash.com/photo-1454165804606-c3d57bc86b40?w=800",
                    ["BBA-FIN"] = "https://images.unsplash.com/photo-1591696205602-2f950c417cb9?w=800",
                    ["BSC-MATH"] = "https://images.unsplash.com/photo-1635070041078-e363dbe005cb?w=800",
                    ["BSC-PHY"] = "https://images.unsplash.com/photo-1636466497217-26a8cbeaf0aa?w=800",
                    ["BSC-CHEM"] = "https://images.unsplash.com/photo-1532094349884-543bc11b234d?w=800",
                    ["BSC-BIO"] = "https://images.unsplash.com/photo-1559757148-5c350d0d3c56?w=800",
                    ["BA-ECO"] = "https://images.unsplash.com/photo-1611974789855-9c2a0a7236a3?w=800"
                };

                var courses = new[]
                {
                    new Course
                    {
                        Code = "BSC-CS",
                        Name = "Bachelor of Science in Computer Science",
                        DurationMonths = 48,
                        Fee = 2500,
                        DepartmentId = depLookup["CS"],
                        Description = "Comprehensive 4-year program covering programming, algorithms, software engineering, AI, machine learning, cybersecurity, and database systems. Includes industry internships and capstone projects."
                    },
                    new Course
                    {
                        Code = "BSC-IT",
                        Name = "Bachelor of Science in Information Technology",
                        DurationMonths = 48,
                        Fee = 2300,
                        DepartmentId = depLookup["CS"],
                        Description = "Focused on practical IT skills including network administration, web development, system analysis, cloud computing, and IT project management."
                    },
                    new Course
                    {
                        Code = "BSC-ENG",
                        Name = "Bachelor of Science in Engineering",
                        DurationMonths = 48,
                        Fee = 2800,
                        DepartmentId = depLookup["ENG"],
                        Description = "Multi-disciplinary engineering program with specializations in mechanical, electrical, civil, and chemical engineering. Strong emphasis on practical lab work and industry collaboration."
                    },
                    new Course
                    {
                        Code = "BBA-MGMT",
                        Name = "Bachelor of Business Administration - Management",
                        DurationMonths = 36,
                        Fee = 2000,
                        DepartmentId = depLookup["BBA"],
                        Description = "Comprehensive business education covering management principles, organizational behavior, strategic planning, and leadership development."
                    },
                    new Course
                    {
                        Code = "BBA-FIN",
                        Name = "Bachelor of Business Administration - Finance",
                        DurationMonths = 36,
                        Fee = 2200,
                        DepartmentId = depLookup["BBA"],
                        Description = "Specialized finance program covering investment analysis, corporate finance, banking, financial markets, and risk management."
                    },
                    new Course
                    {
                        Code = "BSC-MATH",
                        Name = "Bachelor of Science in Mathematics",
                        DurationMonths = 36,
                        Fee = 1800,
                        DepartmentId = depLookup["MATH"],
                        Description = "Pure and applied mathematics with emphasis on analysis, algebra, geometry, statistics, and mathematical modeling."
                    },
                    new Course
                    {
                        Code = "BSC-PHY",
                        Name = "Bachelor of Science in Physics",
                        DurationMonths = 36,
                        Fee = 2000,
                        DepartmentId = depLookup["PHY"],
                        Description = "Comprehensive physics education covering classical mechanics, quantum physics, thermodynamics, electromagnetism, and modern physics applications."
                    },
                    new Course
                    {
                        Code = "BSC-CHEM",
                        Name = "Bachelor of Science in Chemistry",
                        DurationMonths = 36,
                        Fee = 2100,
                        DepartmentId = depLookup["CHEM"],
                        Description = "Complete chemistry curriculum including organic, inorganic, physical, and analytical chemistry with extensive laboratory experience."
                    },
                    new Course
                    {
                        Code = "BSC-BIO",
                        Name = "Bachelor of Science in Biology",
                        DurationMonths = 36,
                        Fee = 2200,
                        DepartmentId = depLookup["BIO"],
                        Description = "Modern biology program covering molecular biology, genetics, ecology, biotechnology, and bioinformatics with research opportunities."
                    },
                    new Course
                    {
                        Code = "BA-ECO",
                        Name = "Bachelor of Arts in Economics",
                        DurationMonths = 36,
                        Fee = 1900,
                        DepartmentId = depLookup["ECO"],
                        Description = "Economic theory and practice with focus on microeconomics, macroeconomics, econometrics, and economic policy analysis."
                    }
                };

                // Download images for courses
                foreach (var course in courses)
                {
                    if (courseImageUrls.ContainsKey(course.Code))
                    {
                        var imagePath = await imageDownloadService.DownloadImageAsync(
                            courseImageUrls[course.Code],
                            $"{course.Code.ToLower()}.jpg",
                            "courses");

                        if (imagePath != null)
                        {
                            course.ThumbnailPath = imagePath;
                            logger.LogInformation("📷 Downloaded image for course: {CourseCode}", course.Code);
                        }
                    }
                }

                await context.Courses.AddRangeAsync(courses);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} courses with images", courses.Length);
            }
            else
            {
                logger.LogInformation("⏭️ Courses already exist, skipping...");
            }
        }
        #endregion

        #region Subjects
        private static async Task SeedSubjectsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.Subjects.AnyAsync())
            {
                logger.LogInformation("📖 Seeding subjects...");
                var courseLookup = await context.Courses.ToDictionaryAsync(c => c.Code, c => c.Id);
                var subjects = new List<Subject>();

                // Computer Science Subjects
                if (courseLookup.ContainsKey("BSC-CS"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "CS101", Name = "Programming Fundamentals", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-CS"], Description = "Introduction to programming concepts, problem-solving, and programming languages." },
                        new Subject { Code = "CS102", Name = "Data Structures", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-CS"], Prerequisites = "CS101", Description = "Arrays, linked lists, stacks, queues, trees, graphs, and their applications." },
                        new Subject { Code = "CS201", Name = "Algorithms", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-CS"], Prerequisites = "CS102", Description = "Algorithm design, analysis, sorting, searching, and optimization techniques." },
                        new Subject { Code = "CS202", Name = "Database Systems", Type = SubjectType.Core, Credits = 3, Semester = 3, CourseId = courseLookup["BSC-CS"], Description = "Database design, SQL, normalization, and database management systems." },
                        new Subject { Code = "CS301", Name = "Software Engineering", Type = SubjectType.Core, Credits = 4, Semester = 5, CourseId = courseLookup["BSC-CS"], Prerequisites = "CS201", Description = "Software development lifecycle, project management, and software quality assurance." },
                        new Subject { Code = "CS302", Name = "Web Development", Type = SubjectType.Optional, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-CS"], Description = "HTML, CSS, JavaScript, responsive design, and modern web frameworks." },
                        new Subject { Code = "CS401", Name = "Machine Learning", Type = SubjectType.Optional, Credits = 4, Semester = 7, CourseId = courseLookup["BSC-CS"], Prerequisites = "CS201", Description = "Supervised and unsupervised learning, neural networks, and AI applications." },
                        new Subject { Code = "CS402", Name = "Cybersecurity", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-CS"], Description = "Network security, encryption, ethical hacking, and security protocols." }
                    });
                }

                // Information Technology Subjects
                if (courseLookup.ContainsKey("BSC-IT"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "IT101", Name = "IT Fundamentals", Type = SubjectType.Core, Credits = 3, Semester = 1, CourseId = courseLookup["BSC-IT"], Description = "Introduction to information technology, computer systems, and IT industry." },
                        new Subject { Code = "IT102", Name = "Network Administration", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-IT"], Description = "Network protocols, configuration, troubleshooting, and network security." },
                        new Subject { Code = "IT201", Name = "System Analysis & Design", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-IT"], Prerequisites = "IT101", Description = "System development lifecycle, requirements analysis, and system design." },
                        new Subject { Code = "IT301", Name = "Cloud Computing", Type = SubjectType.Optional, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-IT"], Description = "Cloud platforms, virtualization, and cloud service deployment." },
                        new Subject { Code = "IT401", Name = "IT Project Management", Type = SubjectType.Core, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-IT"], Description = "IT project planning, execution, monitoring, and delivery methodologies." }
                    });
                }

                // Business Administration Subjects
                if (courseLookup.ContainsKey("BBA-MGMT"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "MGMT101", Name = "Principles of Management", Type = SubjectType.Core, Credits = 3, Semester = 1, CourseId = courseLookup["BBA-MGMT"], Description = "Management fundamentals, planning, organizing, leading, and controlling." },
                        new Subject { Code = "MGMT201", Name = "Organizational Behavior", Type = SubjectType.Core, Credits = 3, Semester = 3, CourseId = courseLookup["BBA-MGMT"], Description = "Individual and group behavior in organizations, motivation, and leadership." },
                        new Subject { Code = "MGMT301", Name = "Strategic Management", Type = SubjectType.Core, Credits = 4, Semester = 5, CourseId = courseLookup["BBA-MGMT"], Prerequisites = "MGMT101", Description = "Strategic planning, competitive analysis, and business strategy implementation." },
                        new Subject { Code = "MGMT401", Name = "International Business", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BBA-MGMT"], Description = "Global business environment, international trade, and cross-cultural management." }
                    });
                }

                // Mathematics Subjects
                if (courseLookup.ContainsKey("BSC-MATH"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "MATH101", Name = "Calculus I", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-MATH"], Description = "Limits, derivatives, and applications of differentiation." },
                        new Subject { Code = "MATH102", Name = "Calculus II", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-MATH"], Prerequisites = "MATH101", Description = "Integration, applications of integration, and infinite series." },
                        new Subject { Code = "MATH201", Name = "Linear Algebra", Type = SubjectType.Core, Credits = 3, Semester = 3, CourseId = courseLookup["BSC-MATH"], Description = "Vector spaces, matrices, determinants, and eigenvalues." },
                        new Subject { Code = "MATH301", Name = "Statistics", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-MATH"], Description = "Probability theory, statistical inference, and hypothesis testing." }
                    });
                }

                // Engineering Subjects
                if (courseLookup.ContainsKey("BSC-ENG"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "ENG101", Name = "Engineering Mathematics I", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-ENG"], Description = "Calculus, differential equations, and linear algebra for engineering applications." },
                        new Subject { Code = "ENG102", Name = "Engineering Physics", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-ENG"], Description = "Mechanics, thermodynamics, and electromagnetism for engineers." },
                        new Subject { Code = "ENG201", Name = "Materials Science", Type = SubjectType.Core, Credits = 3, Semester = 3, CourseId = courseLookup["BSC-ENG"], Description = "Properties and applications of engineering materials including metals, polymers, and composites." },
                        new Subject { Code = "ENG202", Name = "Thermodynamics", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-ENG"], Prerequisites = "ENG102", Description = "Laws of thermodynamics, heat engines, and energy conversion systems." },
                        new Subject { Code = "ENG301", Name = "Fluid Mechanics", Type = SubjectType.Core, Credits = 4, Semester = 5, CourseId = courseLookup["BSC-ENG"], Prerequisites = "ENG101", Description = "Fluid statics, dynamics, and applications in engineering systems." },
                        new Subject { Code = "ENG302", Name = "Control Systems", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-ENG"], Description = "Feedback control, stability analysis, and system design." },
                        new Subject { Code = "ENG401", Name = "Renewable Energy Systems", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-ENG"], Description = "Solar, wind, and other renewable energy technologies and their applications." },
                        new Subject { Code = "ENG402", Name = "Project Management", Type = SubjectType.Core, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-ENG"], Description = "Engineering project planning, execution, and management principles." }
                    });
                }

                // Finance Subjects (BBA-FIN)
                if (courseLookup.ContainsKey("BBA-FIN"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "FIN101", Name = "Financial Accounting", Type = SubjectType.Core, Credits = 3, Semester = 1, CourseId = courseLookup["BBA-FIN"], Description = "Basic accounting principles, financial statements, and recording transactions." },
                        new Subject { Code = "FIN102", Name = "Business Mathematics", Type = SubjectType.Core, Credits = 3, Semester = 1, CourseId = courseLookup["BBA-FIN"], Description = "Mathematical concepts for business and finance applications." },
                        new Subject { Code = "FIN201", Name = "Corporate Finance", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BBA-FIN"], Prerequisites = "FIN101", Description = "Capital budgeting, financing decisions, and corporate financial strategy." },
                        new Subject { Code = "FIN202", Name = "Investment Analysis", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BBA-FIN"], Prerequisites = "FIN102", Description = "Portfolio theory, asset valuation, and investment decision-making." },
                        new Subject { Code = "FIN301", Name = "Financial Markets", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BBA-FIN"], Description = "Money markets, capital markets, and financial institutions." },
                        new Subject { Code = "FIN302", Name = "Risk Management", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BBA-FIN"], Description = "Financial risk assessment, hedging strategies, and derivatives." },
                        new Subject { Code = "FIN401", Name = "International Finance", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BBA-FIN"], Description = "Foreign exchange, international investments, and multinational finance." },
                        new Subject { Code = "FIN402", Name = "Financial Planning", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BBA-FIN"], Description = "Personal financial planning, retirement planning, and wealth management." }
                    });
                }

                // Biology Subjects
                if (courseLookup.ContainsKey("BSC-BIO"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "BIO101", Name = "General Biology", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-BIO"], Description = "Cell structure, basic life processes, and introduction to biological systems." },
                        new Subject { Code = "BIO102", Name = "Biochemistry", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-BIO"], Prerequisites = "BIO101", Description = "Chemical processes in living organisms, enzymes, and metabolic pathways." },
                        new Subject { Code = "BIO201", Name = "Genetics", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-BIO"], Prerequisites = "BIO101", Description = "Heredity, gene expression, and molecular genetics." },
                        new Subject { Code = "BIO202", Name = "Microbiology", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-BIO"], Description = "Study of microorganisms, their structure, function, and applications." },
                        new Subject { Code = "BIO301", Name = "Ecology", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-BIO"], Description = "Interactions between organisms and their environment, ecosystem dynamics." },
                        new Subject { Code = "BIO302", Name = "Biotechnology", Type = SubjectType.Optional, Credits = 4, Semester = 5, CourseId = courseLookup["BSC-BIO"], Prerequisites = "BIO201", Description = "Applications of biological systems in technology and industry." },
                        new Subject { Code = "BIO401", Name = "Molecular Biology", Type = SubjectType.Optional, Credits = 4, Semester = 7, CourseId = courseLookup["BSC-BIO"], Prerequisites = "BIO201", Description = "DNA replication, transcription, translation, and gene regulation." },
                        new Subject { Code = "BIO402", Name = "Bioinformatics", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-BIO"], Description = "Computational analysis of biological data and sequences." }
                    });
                }

                // Economics Subjects
                if (courseLookup.ContainsKey("BA-ECO"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "ECO101", Name = "Principles of Economics", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BA-ECO"], Description = "Basic economic concepts, supply and demand, market structures." },
                        new Subject { Code = "ECO102", Name = "Microeconomics", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BA-ECO"], Prerequisites = "ECO101", Description = "Individual decision-making, firm behavior, and market analysis." },
                        new Subject { Code = "ECO201", Name = "Macroeconomics", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BA-ECO"], Prerequisites = "ECO101", Description = "National income, inflation, unemployment, and economic policy." },
                        new Subject { Code = "ECO202", Name = "Economic Statistics", Type = SubjectType.Core, Credits = 3, Semester = 3, CourseId = courseLookup["BA-ECO"], Description = "Statistical methods for economic analysis and data interpretation." },
                        new Subject { Code = "ECO301", Name = "Development Economics", Type = SubjectType.Core, Credits = 4, Semester = 5, CourseId = courseLookup["BA-ECO"], Prerequisites = "ECO201", Description = "Economic development theories, poverty, and growth strategies." },
                        new Subject { Code = "ECO302", Name = "International Trade", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BA-ECO"], Description = "Trade theories, globalization, and international economic relations." },
                        new Subject { Code = "ECO401", Name = "Econometrics", Type = SubjectType.Optional, Credits = 4, Semester = 7, CourseId = courseLookup["BA-ECO"], Prerequisites = "ECO202", Description = "Statistical methods for testing economic theories and forecasting." },
                        new Subject { Code = "ECO402", Name = "Economic Policy Analysis", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BA-ECO"], Prerequisites = "ECO301", Description = "Policy formulation, implementation, and evaluation in economic contexts." }
                    });
                }

                // Physics Subjects (Enhanced)
                if (courseLookup.ContainsKey("BSC-PHY"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "PHY101", Name = "Classical Mechanics", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-PHY"], Description = "Newton's laws, energy, momentum, and rotational motion." },
                        new Subject { Code = "PHY102", Name = "Electromagnetism", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-PHY"], Prerequisites = "PHY101", Description = "Electric and magnetic fields, Maxwell's equations, and electromagnetic waves." },
                        new Subject { Code = "PHY201", Name = "Quantum Physics", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-PHY"], Prerequisites = "PHY102", Description = "Wave-particle duality, Schrodinger equation, and quantum mechanics principles." },
                        new Subject { Code = "PHY202", Name = "Thermodynamics & Statistical Mechanics", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-PHY"], Description = "Laws of thermodynamics, kinetic theory, and statistical distributions." },
                        new Subject { Code = "PHY301", Name = "Solid State Physics", Type = SubjectType.Optional, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-PHY"], Prerequisites = "PHY201", Description = "Crystal structure, electronic properties, and semiconductors." },
                        new Subject { Code = "PHY401", Name = "Nuclear Physics", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-PHY"], Prerequisites = "PHY201", Description = "Nuclear structure, radioactivity, and nuclear reactions." }
                    });
                }

                // Chemistry Subjects (Enhanced)
                if (courseLookup.ContainsKey("BSC-CHEM"))
                {
                    subjects.AddRange(new[]
                    {
                        new Subject { Code = "CHEM101", Name = "General Chemistry", Type = SubjectType.Core, Credits = 4, Semester = 1, CourseId = courseLookup["BSC-CHEM"], Description = "Atomic structure, chemical bonding, and basic reactions." },
                        new Subject { Code = "CHEM102", Name = "Inorganic Chemistry", Type = SubjectType.Core, Credits = 4, Semester = 2, CourseId = courseLookup["BSC-CHEM"], Prerequisites = "CHEM101", Description = "Properties and reactions of inorganic compounds and coordination chemistry." },
                        new Subject { Code = "CHEM201", Name = "Organic Chemistry", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-CHEM"], Prerequisites = "CHEM101", Description = "Carbon compounds, functional groups, and organic reactions." },
                        new Subject { Code = "CHEM202", Name = "Physical Chemistry", Type = SubjectType.Core, Credits = 4, Semester = 3, CourseId = courseLookup["BSC-CHEM"], Prerequisites = "CHEM101", Description = "Thermodynamics, kinetics, and quantum chemistry applications." },
                        new Subject { Code = "CHEM301", Name = "Analytical Chemistry", Type = SubjectType.Core, Credits = 3, Semester = 5, CourseId = courseLookup["BSC-CHEM"], Description = "Quantitative analysis methods and instrumental techniques." },
                        new Subject { Code = "CHEM401", Name = "Medicinal Chemistry", Type = SubjectType.Optional, Credits = 3, Semester = 7, CourseId = courseLookup["BSC-CHEM"], Prerequisites = "CHEM201", Description = "Drug design, synthesis, and pharmaceutical chemistry principles." }
                    });
                }

                await context.Subjects.AddRangeAsync(subjects);
                await context.SaveChangesAsync();

                // Assign faculty to subjects based on department matching
                await AssignFacultyToSubjectsAsync(context, logger);

                logger.LogInformation("✅ Seeded {Count} subjects with faculty assignments", subjects.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Subjects already exist, skipping...");
            }
        }
        #endregion

        #region Faculty
        private static async Task SeedFacultyAsync(AppDbContext context, IImageDownloadService imageDownloadService, ILogger logger)
        {
            if (!await context.Faculties.AnyAsync())
            {
                logger.LogInformation("👨‍🏫 Seeding faculty with photos...");
                var depLookup = await context.Departments.ToDictionaryAsync(d => d.Code, d => d.Id);

                var facultyImageUrls = new[]
                {
                    "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400",
                    "https://images.unsplash.com/photo-1494790108755-2616b612b8f5?w=400",
                    "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?w=400",
                    "https://images.unsplash.com/photo-1438761681033-6461ffad8d80?w=400",
                    "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?w=400",
                    "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400",
                    "https://images.unsplash.com/photo-1506794778202-cad84cf45f1d?w=400",
                    "https://images.unsplash.com/photo-1544005313-94ddf0286df2?w=400"
                };

                var faculty = new[]
                {
                    new Faculty
                    {
                        FullName = "Dr. Sarah Johnson",
                        DepartmentId = depLookup["CS"],
                        Email = "sarah.johnson@itmcollege.edu",
                        Title = "Professor & Head of Computer Science",
                        Phone = "+1-555-0101",
                        Bio = "Dr. Johnson is a leading researcher in artificial intelligence and machine learning with over 15 years of experience in academia and industry. She has published over 50 papers in top-tier conferences.",
                        Qualifications = "Ph.D. in Computer Science (MIT), M.S. in AI (Stanford), B.S. in Mathematics (Harvard)"
                    },
                    new Faculty
                    {
                        FullName = "Dr. Michael Chen",
                        DepartmentId = depLookup["CS"],
                        Email = "michael.chen@itmcollege.edu",
                        Title = "Associate Professor",
                        Phone = "+1-555-0102",
                        Bio = "Specializes in cybersecurity and network protocols. Former security consultant for Fortune 500 companies with expertise in ethical hacking and security auditing.",
                        Qualifications = "Ph.D. in Cybersecurity (Carnegie Mellon), M.S. in Computer Networks (UC Berkeley), CISSP Certified"
                    },
                    new Faculty
                    {
                        FullName = "Dr. Emily Rodriguez",
                        DepartmentId = depLookup["ENG"],
                        Email = "emily.rodriguez@itmcollege.edu",
                        Title = "Professor of Mechanical Engineering",
                        Phone = "+1-555-0103",
                        Bio = "Expert in renewable energy systems and sustainable engineering. Lead researcher on multiple NSF-funded projects in wind and solar energy optimization.",
                        Qualifications = "Ph.D. in Mechanical Engineering (MIT), M.S. in Energy Systems (Stanford), Professional Engineer (PE)"
                    },
                    new Faculty
                    {
                        FullName = "Dr. James Wilson",
                        DepartmentId = depLookup["BBA"],
                        Email = "james.wilson@itmcollege.edu",
                        Title = "Professor of Business Strategy",
                        Phone = "+1-555-0104",
                        Bio = "Former McKinsey consultant with 20 years of experience in strategic management and organizational development. Author of 3 business strategy textbooks.",
                        Qualifications = "Ph.D. in Business Administration (Wharton), MBA (Harvard Business School), CPA"
                    },
                    new Faculty
                    {
                        FullName = "Dr. Lisa Park",
                        DepartmentId = depLookup["MATH"],
                        Email = "lisa.park@itmcollege.edu",
                        Title = "Associate Professor of Mathematics",
                        Phone = "+1-555-0105",
                        Bio = "Research focuses on applied mathematics and statistical modeling for biological systems. Collaborates with medical researchers on disease modeling projects.",
                        Qualifications = "Ph.D. in Applied Mathematics (Princeton), M.S. in Statistics (Stanford), B.S. in Mathematics (Caltech)"
                    },
                    new Faculty
                    {
                        FullName = "Dr. Robert Kim",
                        DepartmentId = depLookup["PHY"],
                        Email = "robert.kim@itmcollege.edu",
                        Title = "Professor of Physics",
                        Phone = "+1-555-0106",
                        Bio = "Theoretical physicist specializing in quantum mechanics and materials science. Has contributed to breakthrough research in quantum computing applications.",
                        Qualifications = "Ph.D. in Theoretical Physics (Harvard), M.S. in Quantum Physics (MIT), Postdoc (CERN)"
                    },
                    new Faculty
                    {
                        FullName = "Dr. Amanda Thompson",
                        DepartmentId = depLookup["CHEM"],
                        Email = "amanda.thompson@itmcollege.edu",
                        Title = "Professor of Organic Chemistry",
                        Phone = "+1-555-0107",
                        Bio = "Leading researcher in pharmaceutical chemistry and drug discovery. Holds 12 patents in novel drug synthesis methods and has industry partnerships with major pharma companies.",
                        Qualifications = "Ph.D. in Organic Chemistry (Caltech), M.S. in Chemical Biology (Harvard), Postdoc (Scripps Research)"
                    },
                    new Faculty
                    {
                        FullName = "Dr. David Martinez",
                        DepartmentId = depLookup["BIO"],
                        Email = "david.martinez@itmcollege.edu",
                        Title = "Associate Professor of Biotechnology",
                        Phone = "+1-555-0108",
                        Bio = "Expert in genetic engineering and bioinformatics. Works on CRISPR gene editing applications and leads the college's biotechnology research lab.",
                        Qualifications = "Ph.D. in Molecular Biology (UCSF), M.S. in Biotechnology (UC San Diego), B.S. in Biology (UCLA)"
                    }
                };

                // Download photos for faculty
                for (int i = 0; i < faculty.Length; i++)
                {
                    var imageUrl = facultyImageUrls[i % facultyImageUrls.Length];
                    var imagePath = await imageDownloadService.DownloadImageAsync(
                        imageUrl,
                        $"faculty_{i + 1}.jpg",
                        "faculty");

                    if (imagePath != null)
                    {
                        faculty[i].PhotoPath = imagePath;
                        logger.LogInformation("📷 Downloaded photo for faculty: {FacultyName}", faculty[i].FullName);
                    }
                }

                await context.Faculties.AddRangeAsync(faculty);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} faculty members with photos", faculty.Length);
            }
            else
            {
                logger.LogInformation("⏭️ Faculty already exist, skipping...");
            }
        }
        #endregion

        #region Class Sections and Timetables
        private static async Task SeedClassSectionsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.ClassSections.AnyAsync())
            {
                logger.LogInformation("🏫 Seeding class sections and timetables...");
                var courses = await context.Courses.ToListAsync();
                var faculty = await context.Faculties.ToListAsync();
                var sections = new List<ClassSection>();
                var timetableEntries = new List<TimetableEntry>();

                foreach (var course in courses)
                {
                    var teacher = faculty[_random.Next(faculty.Count)];

                    // Create 2-3 sections per course
                    var sectionCount = _random.Next(2, 4);
                    for (int i = 1; i <= sectionCount; i++)
                    {
                        var section = new ClassSection
                        {
                            CourseId = course.Id,
                            Section = $"{i}A",
                            Capacity = 40 + _random.Next(20),
                            TeacherId = teacher.Id
                        };
                        sections.Add(section);
                    }
                }

                await context.ClassSections.AddRangeAsync(sections);
                await context.SaveChangesAsync();

                // Create timetable entries
                var savedSections = await context.ClassSections.ToListAsync();
                var subjects = await context.Subjects.ToListAsync();
                var days = Enum.GetValues<DayOfWeekShort>();
                var timeSlots = new[] { "09:00", "11:00", "14:00", "16:00" };
                var rooms = new[] { "A101", "A102", "B201", "B202", "C301", "C302", "Lab1", "Lab2" };

                foreach (var section in savedSections)
                {
                    var courseSubjects = subjects.Where(s => s.CourseId == section.CourseId).Take(3).ToList();

                    for (int i = 0; i < Math.Min(3, courseSubjects.Count); i++)
                    {
                        var day = days[i % days.Length];
                        var startTime = timeSlots[i % timeSlots.Length];
                        var endTime = timeSlots[(i + 1) % timeSlots.Length];
                        var room = rooms[_random.Next(rooms.Length)];

                        timetableEntries.Add(new TimetableEntry
                        {
                            ClassSectionId = section.Id,
                            Day = day,
                            StartTime = startTime,
                            EndTime = endTime,
                            Room = room,
                            SubjectCode = courseSubjects[i].Code
                        });
                    }
                }

                await context.TimetableEntries.AddRangeAsync(timetableEntries);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {SectionCount} class sections and {TimetableCount} timetable entries",
                    sections.Count, timetableEntries.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Class sections already exist, skipping...");
            }
        }
        #endregion

        #region Content (Events, Achievements, Facilities)
        private static async Task SeedContentAsync(AppDbContext context, IImageDownloadService imageDownloadService, ILogger logger)
        {
            // Get admin user for CreatedById
            var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@itmcollege.edu");
            if (adminUser == null)
            {
                logger.LogError("❌ Admin user not found. Cannot seed events without CreatedById.");
                return;
            }

            // Seed Events
            if (!await context.Events.AnyAsync())
            {
                logger.LogInformation("🎉 Seeding events with images...");
                var eventImageUrls = new[]
                {
                    "https://images.unsplash.com/photo-1511632765486-a01980e01a18?w=800", // Tech Symposium
                    "https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=800", // Engineering Competition
                    "https://images.unsplash.com/photo-1562577309-4932fdd64cd1?w=800", // Business Plan Contest
                    "https://images.unsplash.com/photo-1523050854058-8df90110c9f1?w=800", // Science Research
                    "https://images.unsplash.com/photo-1556761175-4b46a572b786?w=800", // Career Fair
                    "https://images.unsplash.com/photo-1555452043-b6769e32c252?w=800", // Cultural Festival
                    "https://images.unsplash.com/photo-1461896836934-ffe607ba8211?w=800", // Sports Tournament
                    "https://images.unsplash.com/photo-1523050854058-8df90110c9f1?w=800", // Alumni Homecoming
                    "https://images.unsplash.com/photo-1556761175-5973dc0f32e7?w=800", // Startup Bootcamp
                    "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09?w=800"  // Sustainability Summit
                };

                var events = new[]
                {
                    new EventItem
                    {
                        Title = "ITM Tech Symposium 2024",
                        Description = "Annual technology conference featuring industry leaders, student presentations, and networking opportunities. Join us for keynote speeches on AI, cybersecurity, and emerging technologies.",
                        EventDateUtc = DateTime.UtcNow.AddDays(30)
                    },
                    new EventItem
                    {
                        Title = "Engineering Design Competition",
                        Description = "Students compete in teams to design and build innovative engineering solutions. Prizes awarded for creativity, functionality, and presentation.",
                        EventDateUtc = DateTime.UtcNow.AddDays(45)
                    },
                    new EventItem
                    {
                        Title = "Business Plan Contest",
                        Description = "Entrepreneurship competition where students present their business ideas to a panel of industry experts and investors.",
                        EventDateUtc = DateTime.UtcNow.AddDays(60)
                    },
                    new EventItem
                    {
                        Title = "Science Research Showcase",
                        Description = "Student research presentations across all science departments. Poster sessions and oral presentations highlighting undergraduate research projects.",
                        EventDateUtc = DateTime.UtcNow.AddDays(75)
                    },
                    new EventItem
                    {
                        Title = "Career Fair 2024",
                        Description = "Meet with representatives from top companies across technology, engineering, finance, and other industries. Opportunities for internships and full-time positions.",
                        EventDateUtc = DateTime.UtcNow.AddDays(90)
                    },
                    new EventItem
                    {
                        Title = "International Students Cultural Festival",
                        Description = "Celebrate diversity with food, music, and cultural performances from students representing over 20 countries. Traditional costumes and cultural exhibitions.",
                        EventDateUtc = DateTime.UtcNow.AddDays(105)
                    },
                    new EventItem
                    {
                        Title = "Annual Sports Tournament",
                        Description = "Inter-department sports competition featuring football, basketball, volleyball, cricket, and track & field events. Team spirit and athletic excellence on display.",
                        EventDateUtc = DateTime.UtcNow.AddDays(120)
                    },
                    new EventItem
                    {
                        Title = "Alumni Homecoming Weekend",
                        Description = "Welcome back graduates from the past decade. Networking sessions, campus tours, and special lectures by successful alumni in various fields.",
                        EventDateUtc = DateTime.UtcNow.AddDays(135)
                    },
                    new EventItem
                    {
                        Title = "Innovation & Startup Bootcamp",
                        Description = "3-day intensive workshop on entrepreneurship, product development, and startup funding. Mentoring sessions with successful entrepreneurs and investors.",
                        EventDateUtc = DateTime.UtcNow.AddDays(150)
                    },
                    new EventItem
                    {
                        Title = "Environmental Sustainability Summit",
                        Description = "Focus on green technology, renewable energy, and sustainable practices. Student projects on environmental solutions and guest speakers from environmental organizations.",
                        EventDateUtc = DateTime.UtcNow.AddDays(165)
                    }
                };

                for (int i = 0; i < events.Length; i++)
                {
                    var imageUrl = eventImageUrls[i % eventImageUrls.Length];
                    var imagePath = await imageDownloadService.DownloadImageAsync(
                        imageUrl,
                        $"event_{i + 1}.jpg",
                        "events");

                    if (imagePath != null)
                    {
                        events[i].ThumbnailPath = imagePath;
                    }
                    
                    // Set CreatedById for foreign key constraint
                    events[i].CreatedById = adminUser.Id;
                }

                await context.Events.AddRangeAsync(events);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} events", events.Length);
            }

            // Seed Achievements
            if (!await context.Achievements.AnyAsync())
            {
                logger.LogInformation("🏆 Seeding achievements with images...");
                var achievementImageUrls = new[]
                {
                    "https://images.unsplash.com/photo-1567427017947-545c5f8d16ad?w=800", // Programming Championship
                    "https://images.unsplash.com/photo-1526304640581-d334cdbbf45e?w=800", // Research Grant
                    "https://images.unsplash.com/photo-1434030216411-0b793f4b4173?w=800", // Business School Ranking
                    "https://images.unsplash.com/photo-1532012197267-da84d127e765?w=800", // Research Publication
                    "https://images.unsplash.com/photo-1441974231531-c6227db76b6e?w=800", // Green Campus
                    "https://images.unsplash.com/photo-1559526324-4b87b5e36e44?w=800", // Student Startups
                    "https://images.unsplash.com/photo-1521737711867-e3b97375f902?w=800", // Industry Partnership
                    "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=800"  // Nobel Prize Alumni
                };

                var achievements = new[]
                {
                    new Achievement
                    {
                        Title = "National Programming Championship Winners",
                        Description = "ITM College Computer Science team won the National Collegiate Programming Contest, competing against 200+ universities nationwide.",
                        DateUtc = DateTime.UtcNow.AddMonths(-3)
                    },
                    new Achievement
                    {
                        Title = "$2M Research Grant Award",
                        Description = "Engineering department received a major federal grant for renewable energy research, the largest in college history.",
                        DateUtc = DateTime.UtcNow.AddMonths(-2)
                    },
                    new Achievement
                    {
                        Title = "Top 10 Business School Ranking",
                        Description = "ITM Business Administration program ranked in top 10 nationwide for graduate employment rates and starting salaries.",
                        DateUtc = DateTime.UtcNow.AddMonths(-1)
                    },
                    new Achievement
                    {
                        Title = "International Research Publication Record",
                        Description = "ITM faculty published 150+ papers in top-tier international journals this year, establishing the college as a research powerhouse.",
                        DateUtc = DateTime.UtcNow.AddMonths(-4)
                    },
                    new Achievement
                    {
                        Title = "Green Campus Certification",
                        Description = "ITM College achieved Platinum status in environmental sustainability, with 100% renewable energy and zero-waste campus operations.",
                        DateUtc = DateTime.UtcNow.AddMonths(-5)
                    },
                    new Achievement
                    {
                        Title = "Student Startup Success Stories",
                        Description = "Over 25 student-founded startups have raised $50M+ in funding, with 5 companies reaching unicorn status within 3 years of graduation.",
                        DateUtc = DateTime.UtcNow.AddMonths(-6)
                    },
                    new Achievement
                    {
                        Title = "Industry Partnership Excellence",
                        Description = "Established partnerships with 100+ leading companies including Google, Microsoft, Tesla, and Goldman Sachs for internships and research collaborations.",
                        DateUtc = DateTime.UtcNow.AddMonths(-7)
                    },
                    new Achievement
                    {
                        Title = "Nobel Prize Alumni Recognition",
                        Description = "ITM College alumnus Dr. Sarah Chen awarded Nobel Prize in Chemistry for groundbreaking work in sustainable energy storage solutions.",
                        DateUtc = DateTime.UtcNow.AddMonths(-8)
                    }
                };

                for (int i = 0; i < achievements.Length; i++)
                {
                    var imageUrl = achievementImageUrls[i % achievementImageUrls.Length];
                    var imagePath = await imageDownloadService.DownloadImageAsync(
                        imageUrl,
                        $"achievement_{i + 1}.jpg",
                        "achievements");

                    if (imagePath != null)
                    {
                        achievements[i].ImagePath = imagePath;
                    }
                }

                await context.Achievements.AddRangeAsync(achievements);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} achievements", achievements.Length);
            }

            // Seed Facilities
            if (!await context.Facilities.AnyAsync())
            {
                logger.LogInformation("🏢 Seeding facilities with images...");
                var facilityImageUrls = new[]
                {
                    "https://images.unsplash.com/photo-1481627834876-b7833e8f5570?w=800",
                    "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?w=800",
                    "https://images.unsplash.com/photo-1571624436279-b272aff752b5?w=800",
                    "https://images.unsplash.com/photo-1555854877-bab0e5fbf2df?w=800",
                    "https://images.unsplash.com/photo-1576013551627-0cc20b96c2a7?w=800"
                };

                var facilities = new[]
                {
                    new Facility
                    {
                        Name = "Central Library & Digital Learning Center",
                        Description = "State-of-the-art library with over 100,000 books, digital resources, study pods, and 24/7 computer access. Features quiet study areas and collaborative spaces."
                    },
                    new Facility
                    {
                        Name = "Advanced Computing Laboratory",
                        Description = "High-performance computing cluster with latest hardware for AI/ML research, software development, and data science projects. Includes specialized workstations for graphics and game development."
                    },
                    new Facility
                    {
                        Name = "Engineering Workshop & Fabrication Lab",
                        Description = "Fully equipped workshop with 3D printers, CNC machines, electronics lab, and traditional machining tools. Students can prototype and build their engineering projects."
                    },
                    new Facility
                    {
                        Name = "Fitness Center & Sports Complex",
                        Description = "Modern gymnasium with basketball/volleyball courts, weight training area, cardio equipment, swimming pool, and outdoor sports fields for football and cricket."
                    },
                    new Facility
                    {
                        Name = "Student Residence Halls",
                        Description = "Comfortable on-campus housing with single and double occupancy rooms, common areas, laundry facilities, and dining hall. Wi-Fi enabled with study areas on each floor."
                    }
                };

                for (int i = 0; i < facilities.Length; i++)
                {
                    var imagePath = await imageDownloadService.DownloadImageAsync(
                        facilityImageUrls[i],
                        $"facility_{i + 1}.jpg",
                        "facilities");

                    if (imagePath != null)
                    {
                        facilities[i].ImagePath = imagePath;
                    }
                }

                await context.Facilities.AddRangeAsync(facilities);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} facilities", facilities.Length);
            }
        }
        #endregion

        #region Students and Admissions
        private static async Task SeedStudentsAndAdmissionsAsync(AppDbContext context, UserManager<User> userManager, ILogger logger)
        {
            if (!await context.Admissions.AnyAsync())
            {
                logger.LogInformation("🎓 Seeding students and admissions...");
                var courses = await context.Courses.ToListAsync();
                var admissions = new List<Admission>();
                var subjects = await context.Subjects.ToListAsync();

                var firstNames = new[] { "John", "Jane", "Michael", "Sarah", "David", "Emily", "Robert", "Lisa", "James", "Maria", "Christopher", "Jennifer", "William", "Elizabeth", "Daniel", "Linda", "Matthew", "Barbara", "Anthony", "Susan" };
                var lastNames = new[] { "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Wilson", "Anderson", "Thomas", "Taylor", "Moore", "Jackson", "Martin" };

                for (int i = 1; i <= 50; i++)
                {
                    var firstName = firstNames[_random.Next(firstNames.Length)];
                    var lastName = lastNames[_random.Next(lastNames.Length)];
                    var course = courses[_random.Next(courses.Count)];
                    var studentId = $"ITM{DateTime.Now.Year}{i:0000}";

                    var statusRand = _random.NextDouble();
                    var status = statusRand < 0.2 ? AdmissionStatus.Waiting :
                                statusRand < 0.6 ? AdmissionStatus.Accepted :
                                statusRand < 0.8 ? AdmissionStatus.Enrolled :
                                statusRand < 0.95 ? AdmissionStatus.NeedInfo : AdmissionStatus.Rejected;

                    var admission = new Admission
                    {
                        StudentId = studentId,
                        FirstName = firstName,
                        LastName = lastName,
                        Email = $"{firstName.ToLower()}.{lastName.ToLower()}{i}@student.itmcollege.edu",
                        Phone = $"+1-555-{_random.Next(1000, 9999)}",
                        CourseCode = course.Code,
                        Status = status,
                        PreviousEducation = $"High School Graduate - GPA: {_random.Next(280, 400) / 100.0:F1}",
                        PlaysSports = _random.NextDouble() < 0.3,
                        MeritScore = _random.Next(60, 100),
                        AcceptanceNote = status == AdmissionStatus.Accepted || status == AdmissionStatus.Enrolled ? "Congratulations! You have been accepted based on your excellent academic record." : null,
                        RejectionNote = status == AdmissionStatus.Rejected ? "Unfortunately, we cannot offer admission at this time due to limited seats." : null,
                        NeedInfoNote = status == AdmissionStatus.NeedInfo ? "Please submit missing transcripts and recommendation letters." : null
                    };

                    admissions.Add(admission);

                    // Create student user for enrolled students
                    if (status == AdmissionStatus.Enrolled)
                    {
                        var studentUser = new User
                        {
                            UserName = admission.Email,
                            Email = admission.Email,
                            Role = UserRole.Student,
                            StudentId = studentId,
                            IsActive = true,
                            EmailConfirmed = true
                        };

                        var result = await userManager.CreateAsync(studentUser, "Student@123");
                        if (result.Succeeded)
                        {
                            await userManager.AddToRoleAsync(studentUser, "Student");
                            logger.LogInformation("👤 Created student user: {Email}", admission.Email);
                        }
                    }
                }

                await context.Admissions.AddRangeAsync(admissions);
                await context.SaveChangesAsync();

                // Add selected subjects for accepted/enrolled students
                var acceptedAdmissions = admissions.Where(a => a.Status == AdmissionStatus.Accepted || a.Status == AdmissionStatus.Enrolled).ToList();
                var admissionSubjects = new List<AdmissionSubject>();

                foreach (var admission in acceptedAdmissions)
                {
                    var courseSubjects = subjects.Where(s => s.Course != null && s.Course.Code == admission.CourseCode).Take(5).ToList();
                    foreach (var subject in courseSubjects)
                    {
                        admissionSubjects.Add(new AdmissionSubject
                        {
                            StudentId = admission.StudentId,
                            SubjectCode = subject.Code,
                            SubjectId = subject.Id
                        });
                    }
                }

                await context.AdmissionSubjects.AddRangeAsync(admissionSubjects);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Seeded {Count} admissions with {SubjectCount} subject selections",
                    admissions.Count, admissionSubjects.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Admissions already exist, skipping...");
            }
        }
        #endregion

        #region Merit List
        private static async Task SeedMeritListAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.MeritList.AnyAsync())
            {
                logger.LogInformation("🏅 Seeding merit list...");
                var enrolledAdmissions = await context.Admissions
                    .Where(a => a.Status == AdmissionStatus.Enrolled)
                    .OrderByDescending(a => a.MeritScore)
                    .ToListAsync();

                var meritItems = new List<MeritListItem>();
                for (int i = 0; i < enrolledAdmissions.Count; i++)
                {
                    var admission = enrolledAdmissions[i];
                    meritItems.Add(new MeritListItem
                    {
                        StudentId = admission.StudentId,
                        StudentName = $"{admission.FirstName} {admission.LastName}",
                        Score = admission.MeritScore,
                        Rank = i + 1,
                        Published = true
                    });
                }

                await context.MeritList.AddRangeAsync(meritItems);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded merit list with {Count} entries", meritItems.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Merit list already exists, skipping...");
            }
        }
        #endregion

        #region Payments
        private static async Task SeedPaymentsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.Payments.AnyAsync())
            {
                logger.LogInformation("💰 Seeding payments...");
                var enrolledAdmissions = await context.Admissions
                    .Where(a => a.Status == AdmissionStatus.Enrolled)
                    .ToListAsync();

                var payments = new List<Payment>();
                var statuses = new[] { PaymentStatus.Completed, PaymentStatus.Pending, PaymentStatus.Failed };

                foreach (var admission in enrolledAdmissions)
                {
                    // Create 1-3 payments per student
                    var paymentCount = _random.Next(1, 4);
                    for (int i = 0; i < paymentCount; i++)
                    {
                        var status = statuses[_random.Next(statuses.Length)];
                        var amount = _random.Next(500, 1500);

                        payments.Add(new Payment
                        {
                            StudentId = admission.StudentId,
                            OrderId = $"ORD-{admission.StudentId}-{i + 1}",
                            CaptureId = status == PaymentStatus.Completed ? $"CAP-{Guid.NewGuid().ToString()[..8]}" : null,
                            Amount = amount,
                            Currency = "USD",
                            Status = status,
                            CompletedAtUtc = status == PaymentStatus.Completed ? DateTime.UtcNow.AddDays(-_random.Next(1, 30)) : null
                        });
                    }
                }

                await context.Payments.AddRangeAsync(payments);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} payments", payments.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Payments already exist, skipping...");
            }
        }
        #endregion

        #region Feedback
        private static async Task SeedFeedbackAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.Feedback.AnyAsync())
            {
                logger.LogInformation("📝 Seeding feedback...");
                var enrolledAdmissions = await context.Admissions
                    .Where(a => a.Status == AdmissionStatus.Enrolled)
                    .Take(20)
                    .ToListAsync();

                var feedbackMessages = new[]
                {
                    "Excellent teaching quality and modern facilities. Very satisfied with the program.",
                    "Great faculty support and practical learning approach. Highly recommend!",
                    "Good course content but could use more hands-on lab time.",
                    "Amazing campus infrastructure and well-organized academic programs.",
                    "Outstanding career guidance and placement support from the college.",
                    "Library resources are extensive and very helpful for research.",
                    "Professors are knowledgeable and always available for student queries.",
                    "The online learning platform is user-friendly and well-designed.",
                    "Good industry connections and internship opportunities.",
                    "Campus food and accommodation facilities could be improved."
                };

                var feedback = new List<Feedback>();
                var feedbackAnalyses = new List<FeedbackAnalysis>();

                foreach (var admission in enrolledAdmissions)
                {
                    var message = feedbackMessages[_random.Next(feedbackMessages.Length)];
                    var rating = _random.Next(3, 6);

                    var feedbackItem = new Feedback
                    {
                        Name = $"{admission.FirstName} {admission.LastName}",
                        Email = admission.Email,
                        Rating = rating,
                        Message = message,
                        StudentId = admission.StudentId
                    };
                    feedback.Add(feedbackItem);

                    // Create feedback analysis
                    var sentiment = rating >= 4 ? "Positive" : rating == 3 ? "Neutral" : "Negative";
                    var analysis = new FeedbackAnalysis
                    {
                        FeedbackId = feedbackItem.Id,
                        Sentiment = sentiment,
                        Summary = $"Student feedback rated {rating}/5 stars with {sentiment.ToLower()} sentiment about college services."
                    };
                    feedbackAnalyses.Add(analysis);
                }

                await context.Feedback.AddRangeAsync(feedback);
                await context.SaveChangesAsync();

                await context.FeedbackAnalyses.AddRangeAsync(feedbackAnalyses);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Seeded {Count} feedback entries with analyses", feedback.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Feedback already exists, skipping...");
            }
        }
        #endregion

        #region Email Logs
        private static async Task SeedEmailLogsAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.EmailLogs.AnyAsync())
            {
                logger.LogInformation("📧 Seeding email logs...");
                var enrolledAdmissions = await context.Admissions
                    .Where(a => a.Status == AdmissionStatus.Enrolled || a.Status == AdmissionStatus.Accepted)
                    .Take(30)
                    .ToListAsync();

                var emailTemplates = new[] { "Welcome", "Admission_Acceptance", "Payment_Confirmation", "Course_Registration", "Fee_Reminder", "Announcement", "Grade_Report" };
                var emailLogs = new List<EmailLog>();

                foreach (var admission in enrolledAdmissions)
                {
                    // Create 2-4 email logs per student
                    var emailCount = _random.Next(2, 5);
                    for (int i = 0; i < emailCount; i++)
                    {
                        var template = emailTemplates[_random.Next(emailTemplates.Length)];
                        var success = _random.NextDouble() > 0.1; // 90% success rate
                        
                        var emailLog = new EmailLog
                        {
                            ToEmail = admission.Email,
                            Template = template,
                            RelatedStudentId = admission.StudentId,
                            Success = success,
                            Error = success ? null : GetRandomEmailError(),
                            CreatedAtUtc = DateTime.UtcNow.AddDays(-_random.Next(1, 60))
                        };
                        emailLogs.Add(emailLog);
                    }
                }

                // Add some system emails without student relation
                var systemEmails = new[]
                {
                    "admin@itmcollege.edu",
                    "info@itmcollege.edu",
                    "support@itmcollege.edu"
                };

                foreach (var email in systemEmails)
                {
                    emailLogs.Add(new EmailLog
                    {
                        ToEmail = email,
                        Template = "System_Backup_Report",
                        Success = true,
                        CreatedAtUtc = DateTime.UtcNow.AddDays(-1)
                    });
                    
                    emailLogs.Add(new EmailLog
                    {
                        ToEmail = email,
                        Template = "Weekly_Statistics",
                        Success = true,
                        CreatedAtUtc = DateTime.UtcNow.AddDays(-7)
                    });
                }

                await context.EmailLogs.AddRangeAsync(emailLogs);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} email logs", emailLogs.Count);
            }
            else
            {
                logger.LogInformation("⏭️ Email logs already exist, skipping...");
            }
        }

        private static string GetRandomEmailError()
        {
            var errors = new[]
            {
                "SMTP server timeout",
                "Invalid email address format",
                "Recipient mailbox full",
                "Temporary network error",
                "Authentication failed",
                "Rate limit exceeded"
            };
            return errors[_random.Next(errors.Length)];
        }
        #endregion

        #region Email Templates
        private static async Task SeedEmailTemplatesAsync(AppDbContext context, ILogger logger)
        {
            if (!await context.EmailTemplates.AnyAsync())
            {
                logger.LogInformation("📧 Seeding email templates...");

                var emailTemplates = new[]
                {
                    new EmailTemplate
                    {
                        Name = "ApplicationConfirmation",
                        Subject = "ITM College - Application Confirmation",
                        Category = "Admission",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>Thank you for submitting your application to ITM College.</p>
                                <p><strong>Your Application Details:</strong></p>
                                <ul>
                                    <li>Student ID: {{StudentId}}</li>
                                    <li>Course: {{Course}}</li>
                                    <li>Application Date: {{ApplicationDate}}</li>
                                </ul>
                                <p>You can check your application status using your Student ID at our website.</p>
                                <p>Best regards,<br/>ITM College Admissions Office</p>
                            </body>
                            </html>",
                        UseAI = false,
                        Variables = "{\"StudentName\": \"Student's full name\", \"StudentId\": \"Generated student ID\", \"Course\": \"Selected course\", \"ApplicationDate\": \"Application submission date\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "ApplicationAccepted",
                        Subject = "🎉 Congratulations! Your Application Has Been Accepted",
                        Category = "Admission",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>🎉 <strong>Congratulations!</strong> We are pleased to inform you that your application has been accepted for the {{Course}} program.</p>
                                <p><strong>Next Steps:</strong></p>
                                <ol>
                                    <li>Log in to your student portal to select your subjects</li>
                                    <li>Complete your tuition payment via PayPal</li>
                                    <li>Await enrollment confirmation and timetable</li>
                                </ol>
                                <p>Payment Link: {{PaymentLink}}</p>
                                <p>Welcome to the ITM College family!</p>
                                <p>Best regards,<br/>ITM College Admissions Team</p>
                            </body>
                            </html>",
                        UseAI = true,
                        AIPromptTemplate = "Write a congratulatory acceptance email for {{StudentName}} who has been accepted to {{Course}} at ITM College. Include payment instructions and next steps.",
                        Variables = "{\"StudentName\": \"Student's full name\", \"Course\": \"Accepted course\", \"PaymentLink\": \"PayPal payment URL\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "ApplicationRejected",
                        Subject = "ITM College - Application Update",
                        Category = "Admission",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>Thank you for your interest in ITM College and for taking the time to apply for the {{Course}} program.</p>
                                <p>After careful consideration, we regret to inform you that we are unable to offer you admission at this time due to limited available seats.</p>
                                <p>{{RejectionNote}}</p>
                                <p>We encourage you to apply again in the future. Thank you for considering ITM College.</p>
                                <p>Best regards,<br/>ITM College Admissions Office</p>
                            </body>
                            </html>",
                        UseAI = true,
                        AIPromptTemplate = "Write a compassionate rejection email for {{StudentName}} who applied to {{Course}}. Be encouraging about future applications.",
                        Variables = "{\"StudentName\": \"Student's full name\", \"Course\": \"Applied course\", \"RejectionNote\": \"Additional rejection notes\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "ApplicationNeedInfo",
                        Subject = "ITM College - Additional Information Required",
                        Category = "Admission",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>Thank you for your application to the {{Course}} program. We are currently reviewing your application.</p>
                                <p>To complete our review, we need the following additional information:</p>
                                <p>{{NeedInfoNote}}</p>
                                <p>Please submit these documents as soon as possible to avoid any delays in processing.</p>
                                <p>Best regards,<br/>ITM College Admissions Office</p>
                            </body>
                            </html>",
                        UseAI = false,
                        Variables = "{\"StudentName\": \"Student's full name\", \"Course\": \"Applied course\", \"NeedInfoNote\": \"Required additional information\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "PaymentConfirmation",
                        Subject = "ITM College - Payment Confirmation",
                        Category = "Payment",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>We have successfully received your payment. Thank you!</p>
                                <p><strong>Payment Details:</strong></p>
                                <ul>
                                    <li>Amount: {{Amount}}</li>
                                    <li>Transaction ID: {{TransactionId}}</li>
                                    <li>Date: {{PaymentDate}}</li>
                                </ul>
                                <p>Your enrollment process is now complete. You will receive your timetable and login credentials shortly.</p>
                                <p>Best regards,<br/>ITM College Finance Office</p>
                            </body>
                            </html>",
                        UseAI = false,
                        Variables = "{\"StudentName\": \"Student's full name\", \"Amount\": \"Payment amount\", \"TransactionId\": \"PayPal transaction ID\", \"PaymentDate\": \"Payment date\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "EnrollmentSuccess",
                        Subject = "🎓 Welcome to ITM College - Enrollment Complete!",
                        Category = "Enrollment",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>🎓 <strong>Welcome to ITM College!</strong> Your enrollment has been successfully completed.</p>
                                <p><strong>Your Account Details:</strong></p>
                                <ul>
                                    <li>Student ID: {{StudentId}}</li>
                                    <li>Login Email: {{LoginEmail}}</li>
                                    <li>Temporary Password: {{TempPassword}}</li>
                                </ul>
                                <p>Please find your class timetable and calendar file attached.</p>
                                <p>We look forward to seeing you on campus!</p>
                                <p>Best regards,<br/>ITM College Student Services</p>
                            </body>
                            </html>",
                        UseAI = true,
                        AIPromptTemplate = "Write an enthusiastic welcome email for {{StudentName}} who has just enrolled at ITM College. Include login credentials and express excitement for their journey.",
                        Variables = "{\"StudentName\": \"Student's full name\", \"StudentId\": \"Student ID\", \"LoginEmail\": \"Login email\", \"TempPassword\": \"Temporary password\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "StatusPasscode",
                        Subject = "ITM College - Status Check Passcode",
                        Category = "Status",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear Student,</p>
                                <p>Here is your passcode to check your application status:</p>
                                <p style='font-size: 24px; font-weight: bold; color: #007bff;'>{{Passcode}}</p>
                                <p><strong>Important:</strong> This passcode expires in 5 minutes for security purposes.</p>
                                <p>Please return to the status check page and enter this passcode along with your Student ID.</p>
                                <p>Best regards,<br/>ITM College Admissions Office</p>
                            </body>
                            </html>",
                        UseAI = false,
                        Variables = "{\"Passcode\": \"6-digit OTP passcode\"}"
                    },
                    new EmailTemplate
                    {
                        Name = "FeeReminder",
                        Subject = "ITM College - Fee Payment Reminder",
                        Category = "Payment",
                        HtmlContent = @"
                            <html>
                            <body>
                                <h2>ITM College</h2>
                                <p>Dear {{StudentName}},</p>
                                <p>This is a friendly reminder that your fee payment is due.</p>
                                <p><strong>Payment Details:</strong></p>
                                <ul>
                                    <li>Amount Due: {{AmountDue}}</li>
                                    <li>Due Date: {{DueDate}}</li>
                                    <li>Description: {{Description}}</li>
                                </ul>
                                <p>Please make your payment at your earliest convenience to avoid any inconvenience.</p>
                                <p>Payment Link: {{PaymentLink}}</p>
                                <p>Best regards,<br/>ITM College Finance Office</p>
                            </body>
                            </html>",
                        UseAI = true,
                        AIPromptTemplate = "Write a polite fee reminder email for {{StudentName}} with amount {{AmountDue}} due on {{DueDate}}.",
                        Variables = "{\"StudentName\": \"Student's full name\", \"AmountDue\": \"Outstanding amount\", \"DueDate\": \"Payment due date\", \"Description\": \"Fee description\", \"PaymentLink\": \"Payment URL\"}"
                    }
                };

                await context.EmailTemplates.AddRangeAsync(emailTemplates);
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Seeded {Count} email templates", emailTemplates.Length);
            }
            else
            {
                logger.LogInformation("⏭️ Email templates already exist, skipping...");
            }
        }
        #endregion

        #region Faculty-Subject Assignment
        private static async Task AssignFacultyToSubjectsAsync(AppDbContext context, ILogger logger)
        {
            logger.LogInformation("👨‍🏫 Assigning faculty to subjects...");
            
            var subjects = await context.Subjects
                .Include(s => s.Course)
                .ThenInclude(c => c.Department)
                .Where(s => s.FacultyId == null)
                .ToListAsync();

            var faculty = await context.Faculties
                .Include(f => f.Department)
                .ToListAsync();

            var assignmentCount = 0;

            foreach (var subject in subjects)
            {
                // Find faculty from the same department as the subject's course
                var suitableFaculty = faculty
                    .Where(f => f.DepartmentId == subject.Course.DepartmentId)
                    .ToList();

                // If no faculty from same department, use any faculty
                if (!suitableFaculty.Any())
                {
                    suitableFaculty = faculty;
                }

                if (suitableFaculty.Any())
                {
                    // Assign a random faculty member from suitable candidates
                    var selectedFaculty = suitableFaculty[_random.Next(suitableFaculty.Count)];
                    subject.FacultyId = selectedFaculty.Id;
                    assignmentCount++;
                }
            }

            await context.SaveChangesAsync();
            logger.LogInformation("✅ Assigned faculty to {Count} subjects", assignmentCount);
        }

        private static async Task SeedReportCategories(AppDbContext context, ILogger logger)
        {
            logger.LogInformation("📊 Seeding report categories...");

            if (await context.ReportCategories.AnyAsync())
            {
                logger.LogInformation("Report categories already exist, skipping...");
                return;
            }

            var categories = new[]
            {
                new ReportCategory
                {
                    Name = "Academic",
                    Description = "Academic performance and educational reports",
                    BadgeClass = "bg-primary",
                    IconClass = "fas fa-graduation-cap",
                    IsActive = true,
                    SortOrder = 1
                },
                new ReportCategory
                {
                    Name = "Admission",
                    Description = "Admission and enrollment reports",
                    BadgeClass = "bg-warning",
                    IconClass = "fas fa-user-plus",
                    IsActive = true,
                    SortOrder = 2
                },
                new ReportCategory
                {
                    Name = "Financial",
                    Description = "Financial and payment reports",
                    BadgeClass = "bg-success",
                    IconClass = "fas fa-dollar-sign",
                    IsActive = true,
                    SortOrder = 3
                },
                new ReportCategory
                {
                    Name = "Operational",
                    Description = "System and operational reports",
                    BadgeClass = "bg-info",
                    IconClass = "fas fa-cogs",
                    IsActive = true,
                    SortOrder = 4
                }
            };

            context.ReportCategories.AddRange(categories);
            await context.SaveChangesAsync();
            logger.LogInformation("✅ Seeded {Count} report categories", categories.Length);
        }

        private static async Task SeedReports(AppDbContext context, ILogger logger)
        {
            logger.LogInformation("📈 Seeding sample reports...");

            if (await context.Reports.AnyAsync())
            {
                logger.LogInformation("Reports already exist, skipping...");
                return;
            }

            var categories = await context.ReportCategories.ToListAsync();
            var academicCategory = categories.FirstOrDefault(c => c.Name == "Academic");
            var admissionCategory = categories.FirstOrDefault(c => c.Name == "Admission");
            var financialCategory = categories.FirstOrDefault(c => c.Name == "Financial");
            var operationalCategory = categories.FirstOrDefault(c => c.Name == "Operational");

            var reports = new List<Report>();

            // Academic Reports
            if (academicCategory != null)
            {
                reports.AddRange(new[]
                {
                    new Report
                    {
                        Title = "Student Performance Analysis - Q4 2024",
                        Description = "Comprehensive analysis of student grades and performance metrics",
                        CategoryId = academicCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Admin User",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        CompletedAt = DateTime.Now.AddDays(-1),
                        FilePath = "/reports/student-performance-q4-2024.pdf",
                        FileFormat = "PDF",
                        FileSize = 2048576,
                        Parameters = "{\"period\":\"Q4 2024\",\"includeGrades\":true}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Course Completion Rates",
                        Description = "Analysis of course completion and dropout rates by department",
                        CategoryId = academicCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Academic Manager",
                        CreatedAt = DateTime.Now.AddDays(-2),
                        CompletedAt = DateTime.Now.AddDays(-2),
                        FilePath = "/reports/course-completion-rates.pdf",
                        FileFormat = "PDF",
                        FileSize = 1536000,
                        Parameters = "{\"year\":2024,\"semester\":\"Fall\"}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Faculty Performance Report",
                        Description = "Assessment of faculty teaching effectiveness and student feedback",
                        CategoryId = academicCategory.Id,
                        Status = "Processing",
                        CreatedBy = "HR Manager",
                        CreatedAt = DateTime.Now.AddHours(-2),
                        Parameters = "{\"evaluationPeriod\":\"2024\",\"includeFeedback\":true}",
                        IsDeleted = false
                    }
                });
            }

            // Admission Reports
            if (admissionCategory != null)
            {
                reports.AddRange(new[]
                {
                    new Report
                    {
                        Title = "Monthly Admissions Summary",
                        Description = "Overview of all applications received in the current month",
                        CategoryId = admissionCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Admission Officer",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        CompletedAt = DateTime.Now.AddDays(-1),
                        FilePath = "/reports/monthly-admissions.pdf",
                        FileFormat = "PDF",
                        FileSize = 1024000,
                        Parameters = "{\"month\":\"December\",\"year\":2024}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Department-wise Applications",
                        Description = "Applications breakdown by department and program",
                        CategoryId = admissionCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Admission Manager",
                        CreatedAt = DateTime.Now.AddDays(-3),
                        CompletedAt = DateTime.Now.AddDays(-3),
                        FilePath = "/reports/department-applications.pdf",
                        FileFormat = "PDF",
                        FileSize = 1792000,
                        Parameters = "{\"period\":\"Fall 2024\",\"groupBy\":\"department\"}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Admission Status Report",
                        Description = "Detailed status of all pending applications",
                        CategoryId = admissionCategory.Id,
                        Status = "Processing",
                        CreatedBy = "Admission Officer",
                        CreatedAt = DateTime.Now.AddHours(-1),
                        Parameters = "{\"status\":\"pending\",\"priority\":\"high\"}",
                        IsDeleted = false
                    }
                });
            }

            // Financial Reports
            if (financialCategory != null)
            {
                reports.AddRange(new[]
                {
                    new Report
                    {
                        Title = "Monthly Revenue Summary",
                        Description = "Comprehensive monthly revenue breakdown and analysis",
                        CategoryId = financialCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Finance Manager",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        CompletedAt = DateTime.Now.AddDays(-1),
                        FilePath = "/reports/monthly-revenue.pdf",
                        FileFormat = "PDF",
                        FileSize = 2560000,
                        Parameters = "{\"month\":\"December\",\"year\":2024,\"includeBreakdown\":true}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Outstanding Payments Report",
                        Description = "Detailed list of all pending and overdue payments",
                        CategoryId = financialCategory.Id,
                        Status = "Ready",
                        CreatedBy = "Finance Officer",
                        CreatedAt = DateTime.Now.AddDays(-2),
                        CompletedAt = DateTime.Now.AddDays(-2),
                        FilePath = "/reports/outstanding-payments.pdf",
                        FileFormat = "PDF",
                        FileSize = 1280000,
                        Parameters = "{\"status\":\"overdue\",\"includeDetails\":true}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Fee Structure Analysis",
                        Description = "Analysis of fee collection efficiency and trends",
                        CategoryId = financialCategory.Id,
                        Status = "Processing",
                        CreatedBy = "Finance Manager",
                        CreatedAt = DateTime.Now.AddHours(-3),
                        Parameters = "{\"period\":\"2024\",\"analysisType\":\"trend\"}",
                        IsDeleted = false
                    }
                });
            }

            // Operational Reports
            if (operationalCategory != null)
            {
                reports.AddRange(new[]
                {
                    new Report
                    {
                        Title = "System Performance Report",
                        Description = "Analysis of system performance metrics and uptime",
                        CategoryId = operationalCategory.Id,
                        Status = "Ready",
                        CreatedBy = "System Admin",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        CompletedAt = DateTime.Now.AddDays(-1),
                        FilePath = "/reports/system-performance.pdf",
                        FileFormat = "PDF",
                        FileSize = 3072000,
                        Parameters = "{\"period\":\"monthly\",\"metrics\":[\"uptime\",\"response_time\"]}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "User Activity Report",
                        Description = "Analysis of user login patterns and system usage",
                        CategoryId = operationalCategory.Id,
                        Status = "Ready",
                        CreatedBy = "IT Manager",
                        CreatedAt = DateTime.Now.AddDays(-2),
                        CompletedAt = DateTime.Now.AddDays(-2),
                        FilePath = "/reports/user-activity.pdf",
                        FileFormat = "PDF",
                        FileSize = 2048000,
                        Parameters = "{\"period\":\"weekly\",\"includePatterns\":true}",
                        IsDeleted = false
                    },
                    new Report
                    {
                        Title = "Support Ticket Analysis",
                        Description = "Detailed analysis of support tickets and resolution times",
                        CategoryId = operationalCategory.Id,
                        Status = "Processing",
                        CreatedBy = "Support Manager",
                        CreatedAt = DateTime.Now.AddHours(-2),
                        Parameters = "{\"period\":\"monthly\",\"includeResolution\":true}",
                        IsDeleted = false
                    }
                });
            }

            context.Reports.AddRange(reports);
            await context.SaveChangesAsync();
            logger.LogInformation("✅ Seeded {Count} sample reports", reports.Count);
        }
        #endregion
    }
}