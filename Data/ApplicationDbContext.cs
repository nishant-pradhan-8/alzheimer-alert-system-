using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<MissingCase> MissingCases => Set<MissingCase>();

    public DbSet<CaseUpdate> CaseUpdates => Set<CaseUpdate>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Area).HasMaxLength(100);
        });

        builder.Entity<Patient>(entity =>
        {
            entity.ToTable("Patients");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(100);
            entity.Property(p => p.CaregiverId).IsRequired().HasMaxLength(450);
            entity.Property(p => p.PhotoUrl).HasMaxLength(500);
            entity.Property(p => p.MedicalNotes).HasMaxLength(2000);
            entity.Property(p => p.FamiliarPlaces).HasMaxLength(1000);
            entity.Property(p => p.EmergencyContact).HasMaxLength(200);
            entity.Property(p => p.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(p => p.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.Property(p => p.Gender).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(p => p.CaregiverId);

            entity.HasOne(p => p.Caregiver)
                .WithMany()
                .HasForeignKey(p => p.CaregiverId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MissingCase>(entity =>
        {
            entity.ToTable("MissingCases");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.LastSeenLocation).IsRequired().HasMaxLength(300);
            entity.Property(c => c.Clothing).HasMaxLength(500);
            entity.Property(c => c.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(c => c.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(c => c.PatientId);
            entity.HasIndex(c => c.Status);

            entity.HasOne(c => c.Patient)
                .WithMany()
                .HasForeignKey(c => c.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CaseUpdate>(entity =>
        {
            entity.ToTable("CaseUpdates");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Message).IsRequired().HasMaxLength(2000);
            entity.Property(u => u.CreatedBy).IsRequired().HasMaxLength(450);
            entity.HasIndex(u => u.CaseId);

            entity.HasOne(u => u.Case)
                .WithMany(c => c.Updates)
                .HasForeignKey(u => u.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
