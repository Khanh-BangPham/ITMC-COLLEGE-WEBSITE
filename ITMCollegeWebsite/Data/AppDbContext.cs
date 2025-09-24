using ITMCollegeWebsite.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace ITMCollegeWebsite.Data
{
    public class AppDbContext : IdentityDbContext<User>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Users DbSet provided by IdentityDbContext<User>
        public DbSet<Admission> Admissions => Set<Admission>();
        public DbSet<AdmissionSubject> AdmissionSubjects => Set<AdmissionSubject>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<Faculty> Faculties => Set<Faculty>();
        public DbSet<ClassSection> ClassSections => Set<ClassSection>();
        public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<PayPalTransaction> PayPalTransactions => Set<PayPalTransaction>();
        public DbSet<Feedback> Feedback => Set<Feedback>();
        public DbSet<FeedbackAnalysis> FeedbackAnalyses => Set<FeedbackAnalysis>();
        public DbSet<EventItem> Events => Set<EventItem>();
        public DbSet<Achievement> Achievements => Set<Achievement>();
        public DbSet<Facility> Facilities => Set<Facility>();
        public DbSet<MeritListItem> MeritList => Set<MeritListItem>();
        public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
        public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
        public DbSet<AdmissionDocument> AdmissionDocuments => Set<AdmissionDocument>();
        public DbSet<OtpAttempt> OtpAttempts => Set<OtpAttempt>();
        public DbSet<Assignment> Assignments => Set<Assignment>();
        public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
        public DbSet<MessageThread> MessageThreads => Set<MessageThread>();
        public DbSet<MessageThreadParticipant> MessageThreadParticipants => Set<MessageThreadParticipant>();
        public DbSet<Announcement> Announcements => Set<Announcement>();
        public DbSet<AnnouncementRead> AnnouncementReads => Set<AnnouncementRead>();
        public DbSet<AnnouncementSubscription> AnnouncementSubscriptions => Set<AnnouncementSubscription>();
        public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
        public DbSet<SupportTicketComment> SupportTicketComments => Set<SupportTicketComment>();
        public DbSet<CourseMaterial> CourseMaterials => Set<CourseMaterial>();
        public DbSet<MaterialFavorite> MaterialFavorites => Set<MaterialFavorite>();
        public DbSet<MaterialRead> MaterialReads => Set<MaterialRead>();
        public DbSet<Certificate> Certificates => Set<Certificate>();
        public DbSet<StudentCertificate> StudentCertificates => Set<StudentCertificate>();
        public DbSet<CareerOpportunity> CareerOpportunities => Set<CareerOpportunity>();
        public DbSet<JobApplication> JobApplications => Set<JobApplication>();
        public DbSet<HandbookContent> HandbookContents => Set<HandbookContent>();
        public DbSet<FAQ> FAQs => Set<FAQ>();
        
        // Reports DbSets
        public DbSet<Report> Reports => Set<Report>();
        public DbSet<ReportCategory> ReportCategories => Set<ReportCategory>();
        public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
        public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();
        public DbSet<Session> Sessions => Set<Session>();
        public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();
        public DbSet<ForumCategory> ForumCategories => Set<ForumCategory>();
        public DbSet<ForumTopic> ForumTopics => Set<ForumTopic>();
        public DbSet<ForumPost> ForumPosts => Set<ForumPost>();
        public DbSet<ForumLike> ForumLikes => Set<ForumLike>();
        public DbSet<ForumSubscription> ForumSubscriptions => Set<ForumSubscription>();
        public DbSet<ForumReport> ForumReports => Set<ForumReport>();
        public DbSet<DownloadFile> DownloadFiles => Set<DownloadFile>();
        public DbSet<DownloadHistory> DownloadHistories => Set<DownloadHistory>();
        public DbSet<SoftwareDownload> SoftwareDownloads => Set<SoftwareDownload>();
        public DbSet<Grade> Grades => Set<Grade>();
        public DbSet<Attendance> Attendances => Set<Attendance>();
        public DbSet<AttendanceSummary> AttendanceSummaries => Set<AttendanceSummary>();
        public DbSet<Enrollment> Enrollments => Set<Enrollment>();
        public DbSet<EventItem> EventItems => Set<EventItem>();
        public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();
        public DbSet<EventAttachment> EventAttachments => Set<EventAttachment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserName)
                .IsUnique();

            modelBuilder.Entity<Admission>()
                .HasIndex(a => a.StudentId)
                .IsUnique();

            modelBuilder.Entity<AdmissionSubject>()
                .HasIndex(x => new { x.StudentId, x.SubjectCode })
                .IsUnique();

            modelBuilder.Entity<Department>()
                .HasIndex(d => d.Code).IsUnique();
            modelBuilder.Entity<Course>()
                .HasIndex(c => c.Code).IsUnique();
            modelBuilder.Entity<Subject>()
                .HasIndex(s => s.Code).IsUnique();

            modelBuilder.Entity<Course>()
                .HasOne(c => c.Department)
                .WithMany(d => d.Courses)
                .HasForeignKey(c => c.DepartmentId);

            modelBuilder.Entity<Subject>()
                .HasOne(s => s.Course)
                .WithMany(c => c.Subjects)
                .HasForeignKey(s => s.CourseId);

            modelBuilder.Entity<ClassSection>()
                .HasOne(cs => cs.Course)
                .WithMany(c => c.Classes)
                .HasForeignKey(cs => cs.CourseId);

            modelBuilder.Entity<ClassSection>()
                .HasOne(cs => cs.Teacher)
                .WithMany()
                .HasForeignKey(cs => cs.TeacherId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TimetableEntry>()
                .HasOne(t => t.ClassSection)
                .WithMany(c => c.Timetable)
                .HasForeignKey(t => t.ClassSectionId);

            modelBuilder.Entity<FeedbackAnalysis>()
                .HasOne(fa => fa.Feedback)
                .WithMany()
                .HasForeignKey(fa => fa.FeedbackId);

            // Decimal precisions
            modelBuilder.Entity<Course>()
                .Property(c => c.Fee)
                .HasPrecision(18, 2);
            modelBuilder.Entity<MeritListItem>()
                .Property(m => m.Score)
                .HasPrecision(5, 2);
            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);
            
            // Fix warnings for decimal properties
            modelBuilder.Entity<Admission>()
                .Property(a => a.MeritScore)
                .HasPrecision(5, 2);
            modelBuilder.Entity<Subject>()
                .Property(s => s.AdditionalFee)
                .HasPrecision(18, 2);

            // Assignment relationships
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.SubjectId);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Faculty)
                .WithMany()
                .HasForeignKey(a => a.FacultyId);

            modelBuilder.Entity<AssignmentSubmission>()
                .HasOne(s => s.Assignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(s => s.AssignmentId);

            modelBuilder.Entity<AssignmentSubmission>()
                .HasOne(s => s.Student)
                .WithMany()
                .HasForeignKey(s => s.StudentId);

            modelBuilder.Entity<AssignmentSubmission>()
                .HasOne(s => s.GradedByFaculty)
                .WithMany()
                .HasForeignKey(s => s.GradedByFacultyId)
                .OnDelete(DeleteBehavior.NoAction);

            // Message relationships
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Recipient)
                .WithMany()
                .HasForeignKey(m => m.RecipientId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.ParentMessage)
                .WithMany(m => m.Replies)
                .HasForeignKey(m => m.ParentMessageId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MessageAttachment>()
                .HasOne(a => a.Message)
                .WithMany(m => m.Attachments)
                .HasForeignKey(a => a.MessageId);

            modelBuilder.Entity<MessageThread>()
                .HasOne(t => t.Initiator)
                .WithMany()
                .HasForeignKey(t => t.InitiatorId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MessageThreadParticipant>()
                .HasOne(p => p.Thread)
                .WithMany(t => t.Participants)
                .HasForeignKey(p => p.ThreadId);

            modelBuilder.Entity<MessageThreadParticipant>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Announcement relationships
            modelBuilder.Entity<Announcement>()
                .HasOne(a => a.PostedBy)
                .WithMany()
                .HasForeignKey(a => a.PostedById)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AnnouncementRead>()
                .HasOne(ar => ar.Announcement)
                .WithMany(a => a.ReadByUsers)
                .HasForeignKey(ar => ar.AnnouncementId);

            modelBuilder.Entity<AnnouncementRead>()
                .HasOne(ar => ar.User)
                .WithMany()
                .HasForeignKey(ar => ar.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AnnouncementSubscription>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Unique constraints for announcements
            modelBuilder.Entity<AnnouncementRead>()
                .HasIndex(ar => new { ar.AnnouncementId, ar.UserId })
                .IsUnique();

            modelBuilder.Entity<AnnouncementSubscription>()
                .HasIndex(s => new { s.UserId, s.Category })
                .IsUnique();

            // Support ticket relationships
            modelBuilder.Entity<SupportTicket>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SupportTicket>()
                .HasOne(t => t.AssignedTo)
                .WithMany()
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SupportTicketComment>()
                .HasOne(c => c.Ticket)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TicketId);

            modelBuilder.Entity<SupportTicketComment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Course material relationships
            modelBuilder.Entity<CourseMaterial>()
                .HasOne(m => m.Subject)
                .WithMany()
                .HasForeignKey(m => m.SubjectId);

            modelBuilder.Entity<CourseMaterial>()
                .HasOne(m => m.UploadedBy)
                .WithMany()
                .HasForeignKey(m => m.UploadedById)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MaterialFavorite>()
                .HasOne(f => f.Material)
                .WithMany(m => m.Favorites)
                .HasForeignKey(f => f.MaterialId);

            modelBuilder.Entity<MaterialFavorite>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MaterialRead>()
                .HasOne(r => r.Material)
                .WithMany(m => m.ReadBy)
                .HasForeignKey(r => r.MaterialId);

            modelBuilder.Entity<MaterialRead>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Unique constraints for materials
            modelBuilder.Entity<MaterialFavorite>()
                .HasIndex(f => new { f.MaterialId, f.UserId })
                .IsUnique();

            // Certificate relationships
            modelBuilder.Entity<StudentCertificate>()
                .HasOne(sc => sc.Certificate)
                .WithMany(c => c.StudentCertificates)
                .HasForeignKey(sc => sc.CertificateId);

            modelBuilder.Entity<StudentCertificate>()
                .HasOne(sc => sc.Student)
                .WithMany()
                .HasForeignKey(sc => sc.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<StudentCertificate>()
                .HasIndex(sc => new { sc.CertificateId, sc.StudentId })
                .IsUnique();

            modelBuilder.Entity<StudentCertificate>()
                .HasIndex(sc => sc.CertificateCode)
                .IsUnique();

            modelBuilder.Entity<StudentCertificate>()
                .Property(sc => sc.Score)
                .HasPrecision(5, 2);

            // Career opportunity relationships
            modelBuilder.Entity<JobApplication>()
                .HasOne(ja => ja.Opportunity)
                .WithMany(co => co.Applications)
                .HasForeignKey(ja => ja.OpportunityId);

            modelBuilder.Entity<JobApplication>()
                .HasOne(ja => ja.Student)
                .WithMany()
                .HasForeignKey(ja => ja.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<JobApplication>()
                .HasIndex(ja => new { ja.OpportunityId, ja.StudentId })
                .IsUnique();

            modelBuilder.Entity<CareerOpportunity>()
                .Property(co => co.SalaryMin)
                .HasPrecision(18, 2);

            modelBuilder.Entity<CareerOpportunity>()
                .Property(co => co.SalaryMax)
                .HasPrecision(18, 2);

            // Forum relationships
            modelBuilder.Entity<ForumTopic>()
                .HasOne(t => t.Category)
                .WithMany(c => c.Topics)
                .HasForeignKey(t => t.CategoryId);

            modelBuilder.Entity<ForumTopic>()
                .HasOne(t => t.Author)
                .WithMany()
                .HasForeignKey(t => t.AuthorId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumPost>()
                .HasOne(p => p.Topic)
                .WithMany(t => t.Posts)
                .HasForeignKey(p => p.TopicId);

            modelBuilder.Entity<ForumPost>()
                .HasOne(p => p.Author)
                .WithMany()
                .HasForeignKey(p => p.AuthorId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumPost>()
                .HasOne(p => p.ParentPost)
                .WithMany(p => p.Replies)
                .HasForeignKey(p => p.ParentPostId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumLike>()
                .HasOne(l => l.Post)
                .WithMany(p => p.Likes)
                .HasForeignKey(l => l.PostId);

            modelBuilder.Entity<ForumLike>()
                .HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumSubscription>()
                .HasOne(s => s.Topic)
                .WithMany(t => t.Subscriptions)
                .HasForeignKey(s => s.TopicId);

            modelBuilder.Entity<ForumSubscription>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumReport>()
                .HasOne(r => r.Post)
                .WithMany(p => p.Reports)
                .HasForeignKey(r => r.PostId);

            modelBuilder.Entity<ForumReport>()
                .HasOne(r => r.ReportedBy)
                .WithMany()
                .HasForeignKey(r => r.ReportedById)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ForumReport>()
                .HasOne(r => r.ReviewedBy)
                .WithMany()
                .HasForeignKey(r => r.ReviewedById)
                .OnDelete(DeleteBehavior.NoAction);

            // Unique constraints for forum
            modelBuilder.Entity<ForumLike>()
                .HasIndex(l => new { l.PostId, l.UserId })
                .IsUnique();

            modelBuilder.Entity<ForumSubscription>()
                .HasIndex(s => new { s.TopicId, s.UserId })
                .IsUnique();

            // Download file relationships
            modelBuilder.Entity<DownloadHistory>()
                .HasOne(dh => dh.DownloadFile)
                .WithMany(df => df.DownloadHistories)
                .HasForeignKey(dh => dh.DownloadFileId);

            modelBuilder.Entity<DownloadHistory>()
                .HasOne(dh => dh.User)
                .WithMany()
                .HasForeignKey(dh => dh.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Grade relationships
            modelBuilder.Entity<Grade>()
                .HasOne(g => g.Student)
                .WithMany()
                .HasForeignKey(g => g.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Grade>()
                .HasOne(g => g.Subject)
                .WithMany()
                .HasForeignKey(g => g.SubjectId);

            modelBuilder.Entity<Grade>()
                .HasOne(g => g.Assignment)
                .WithMany()
                .HasForeignKey(g => g.AssignmentId);

            modelBuilder.Entity<Grade>()
                .HasOne(g => g.GradedByFaculty)
                .WithMany()
                .HasForeignKey(g => g.GradedByFacultyId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Grade>()
                .HasIndex(g => new { g.StudentId, g.AssignmentId })
                .IsUnique();

            // Attendance relationships
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.SubjectId);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.MarkedByFaculty)
                .WithMany()
                .HasForeignKey(a => a.MarkedByFacultyId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Attendance>()
                .HasIndex(a => new { a.StudentId, a.SubjectId, a.ClassDate })
                .IsUnique();

            // EventItem relationships
            modelBuilder.Entity<EventItem>()
                .HasOne(e => e.CreatedBy)
                .WithMany()
                .HasForeignKey(e => e.CreatedById)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<EventItem>()
                .HasOne(e => e.UpdatedBy)
                .WithMany()
                .HasForeignKey(e => e.UpdatedById)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<EventItem>()
                .HasIndex(e => e.EventDate);

            modelBuilder.Entity<EventItem>()
                .HasIndex(e => e.Type);

            // EventRegistration relationships
            modelBuilder.Entity<EventRegistration>()
                .HasOne(er => er.Event)
                .WithMany(e => e.Registrations)
                .HasForeignKey(er => er.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventRegistration>()
                .HasOne(er => er.User)
                .WithMany()
                .HasForeignKey(er => er.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<EventRegistration>()
                .HasIndex(er => new { er.EventId, er.UserId })
                .IsUnique();

            // EventAttachment relationships
            modelBuilder.Entity<EventAttachment>()
                .HasOne(ea => ea.Event)
                .WithMany(e => e.Attachments)
                .HasForeignKey(ea => ea.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventAttachment>()
                .HasOne(ea => ea.UploadedBy)
                .WithMany()
                .HasForeignKey(ea => ea.UploadedById)
                .OnDelete(DeleteBehavior.NoAction);

            // Enrollment relationships
            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.ClassSection)
                .WithMany()
                .HasForeignKey(e => e.ClassSectionId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Enrollment>()
                .HasIndex(e => new { e.StudentId, e.CourseId })
                .IsUnique();

            // AttendanceSummary is a keyless entity (view)
            modelBuilder.Entity<AttendanceSummary>()
                .HasNoKey();

            // Fix cascade path conflicts
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.SubjectId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Faculty)
                .WithMany()
                .HasForeignKey(a => a.FacultyId)
                .OnDelete(DeleteBehavior.NoAction);

            // Fix AdmissionSubjects cascade conflict
            modelBuilder.Entity<AdmissionSubject>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.SubjectId)
                .OnDelete(DeleteBehavior.NoAction);

            // Fix decimal precision warnings
            modelBuilder.Entity<Admission>()
                .Property(a => a.Score)
                .HasPrecision(5, 2);

            modelBuilder.Entity<AttendanceSummary>()
                .Property(a => a.AttendancePercentage)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Enrollment>()
                .Property(e => e.FinalGrade)
                .HasPrecision(5, 2);

            modelBuilder.Entity<EventItem>()
                .Property(e => e.Fee)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Grade>()
                .Property(g => g.NumericGrade)
                .HasPrecision(5, 2);

        }
    }
}


