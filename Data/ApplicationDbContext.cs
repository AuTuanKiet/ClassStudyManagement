using Microsoft.EntityFrameworkCore;
using ClassStudyManagement.Models;
using AspNetCoreGeneratedDocument;

namespace ClassStudyManagement.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Classroom> Classes { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ClassMember> ClassMembers { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<ClassSubject> ClassSubjects { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationComment> NotificationComments { get; set; }
        public DbSet<LearningMaterial> LearningMaterials { get; set; }
        public DbSet<ChatHistory> ChatHistories { get; set; }
        public DbSet<DeadlineAlert> DeadlineAlerts { get; set; }

        // Views
        public DbSet<StudentDeadline> StudentDeadlines { get; set; }
        public DbSet<PendingSubmission> PendingSubmissions { get; set; }
        public DbSet<StudentAssignmentStatus> StudentAssignmentStatuses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình cho Views
            modelBuilder.Entity<StudentDeadline>()
                .ToView("VW_StudentDeadlines")
                .HasNoKey();

            modelBuilder.Entity<PendingSubmission>()
                .ToView("VW_PendingSubmissions")
                .HasKey(ps => ps.AssignmentID);

            modelBuilder.Entity<StudentAssignmentStatus>()
                .ToView("VW_StudentAssignmentStatus")
                .HasKey(sas => sas.AssignmentID);

            // Cấu hình relationship cho Subject
            modelBuilder.Entity<Subject>()
                .HasOne(s => s.Teacher)
                .WithMany()
                .HasForeignKey(s => s.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho ClassSubject
            modelBuilder.Entity<ClassSubject>()
                .HasOne(cs => cs.Class)
                .WithMany(c => c.ClassSubjects)
                .HasForeignKey(cs => cs.ClassID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ClassSubject>()
                .HasOne(cs => cs.Subject)
                .WithMany(s => s.ClassSubjects)
                .HasForeignKey(cs => cs.SubjectID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ClassSubject>()
                .HasIndex(cs => new { cs.ClassID, cs.SubjectID })
                .IsUnique();

            // Cấu hình relationship cho Assignment
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.SubjectID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Class)
                .WithMany()
                .HasForeignKey(a => a.ClassID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Teacher)
                .WithMany()
                .HasForeignKey(a => a.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho Submission
            modelBuilder.Entity<Submission>()
                .HasOne(s => s.Assignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(s => s.AssignmentID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Submission>()
                .HasOne(s => s.Student)
                .WithMany()
                .HasForeignKey(s => s.StudentID)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho Notification
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Class)
                .WithMany()
                .HasForeignKey(n => n.ClassID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Teacher)
                .WithMany()
                .HasForeignKey(n => n.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho NotificationComment
            modelBuilder.Entity<NotificationComment>()
                .HasOne(nc => nc.Notification)
                .WithMany(n => n.Comments)
                .HasForeignKey(nc => nc.NotificationID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<NotificationComment>()
                .HasOne(nc => nc.User)
                .WithMany()
                .HasForeignKey(nc => nc.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho LearningMaterial
            modelBuilder.Entity<LearningMaterial>()
                .HasOne(lm => lm.Subject)
                .WithMany()
                .HasForeignKey(lm => lm.SubjectID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LearningMaterial>()
                .HasOne(lm => lm.Class)
                .WithMany()
                .HasForeignKey(lm => lm.ClassID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LearningMaterial>()
                .HasOne(lm => lm.Uploader)
                .WithMany()
                .HasForeignKey(lm => lm.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình relationship cho ChatHistory
            modelBuilder.Entity<ChatHistory>()
                .HasOne(ch => ch.User)
                .WithMany()
                .HasForeignKey(ch => ch.UserID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChatHistory>()
                .HasOne(ch => ch.Subject)
                .WithMany()
                .HasForeignKey(ch => ch.SubjectID)
                .OnDelete(DeleteBehavior.SetNull);

            // Cấu hình relationship cho DeadlineAlert
            modelBuilder.Entity<DeadlineAlert>()
                .HasOne(da => da.User)
                .WithMany()
                .HasForeignKey(da => da.UserID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DeadlineAlert>()
                .HasOne(da => da.Assignment)
                .WithMany()
                .HasForeignKey(da => da.AssignmentID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
