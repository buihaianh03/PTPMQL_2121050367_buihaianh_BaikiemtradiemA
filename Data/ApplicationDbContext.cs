using DemoMVC.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamRegistration> ExamRegistrations => Set<ExamRegistration>();
    public DbSet<ExamResult> ExamResults => Set<ExamResult>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Student>()
            .HasIndex(student => student.StudentCode)
            .IsUnique()
            .HasDatabaseName("IX_Students_StudentCode");
        builder.Entity<Student>()
            .Property(student => student.StudentCode)
            .UseCollation("NOCASE");

        builder.Entity<Exam>()
            .HasIndex(exam => exam.ExamCode)
            .IsUnique()
            .HasDatabaseName("IX_Exams_ExamCode");
        builder.Entity<Exam>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_Exams_ScoreRange",
                "CAST(MaximumScore AS REAL) > 0 AND CAST(PassingScore AS REAL) >= 0 AND CAST(PassingScore AS REAL) <= CAST(MaximumScore AS REAL)"));
        builder.Entity<Exam>()
            .Property(exam => exam.ExamCode)
            .UseCollation("NOCASE");

        builder.Entity<ExamRegistration>()
            .HasIndex(registration => new { registration.ExamId, registration.StudentId })
            .IsUnique()
            .HasDatabaseName("IX_ExamRegistrations_ExamId_StudentId");
        builder.Entity<ExamRegistration>()
            .HasOne(registration => registration.Exam)
            .WithMany(exam => exam.Registrations)
            .HasForeignKey(registration => registration.ExamId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ExamRegistration>()
            .HasOne(registration => registration.Student)
            .WithMany(student => student.ExamRegistrations)
            .HasForeignKey(registration => registration.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExamResult>()
            .HasIndex(result => new { result.ExamRegistrationId, result.AttemptNumber })
            .IsUnique()
            .HasDatabaseName("IX_ExamResults_Registration_Attempt");
        builder.Entity<ExamResult>()
            .HasOne(result => result.Registration)
            .WithMany(registration => registration.Results)
            .HasForeignKey(result => result.ExamRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
