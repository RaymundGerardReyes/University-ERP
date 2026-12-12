namespace Enrollment.Infrastructure.Persistence;

using Enrollment.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class EnrollmentDbContext(DbContextOptions<EnrollmentDbContext> options) : DbContext(options)
{
    public DbSet<TermRegistration> TermRegistrations => Set<TermRegistration>();
    public DbSet<RegistrationLineItem> RegistrationLineItems => Set<RegistrationLineItem>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("enrollment");

        modelBuilder.Entity<TermRegistration>(entity =>
        {
            entity.ToTable("TermRegistrations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.StudentId).HasMaxLength(100).IsRequired();
            entity.Property(r => r.TermId).HasMaxLength(50).IsRequired();
            entity.Property(r => r.Status).HasMaxLength(50).IsRequired();
            entity.HasMany(r => r.LineItems)
                .WithOne()
                .HasForeignKey("TermRegistrationId")
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RegistrationLineItem>(entity =>
        {
            entity.ToTable("RegistrationLineItems");
            entity.HasKey(li => li.Id);
            entity.Property(li => li.Id).ValueGeneratedNever();
            entity.Property(li => li.SectionId).HasMaxLength(100).IsRequired();
            entity.Property(li => li.CourseCode).HasMaxLength(50).IsRequired();
            entity.Property(li => li.Status).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<WaitlistEntry>(entity =>
        {
            entity.ToTable("WaitlistEntries");
            entity.HasKey(w => w.Id);
            entity.Property(w => w.StudentId).HasMaxLength(100).IsRequired();
            entity.Property(w => w.SectionId).HasMaxLength(100).IsRequired();
            entity.Property(w => w.TermId).HasMaxLength(50).IsRequired();
            entity.Property(w => w.CourseCode).HasMaxLength(50).IsRequired();
            entity.Property(w => w.Status).HasMaxLength(30).IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }
}
