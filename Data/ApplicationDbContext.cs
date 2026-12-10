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

    public DbSet<Sighting> Sightings => Set<Sighting>();

    public DbSet<Alert> Alerts => Set<Alert>();

    public DbSet<AlertSubscription> AlertSubscriptions => Set<AlertSubscription>();

    public DbSet<AwarenessArticle> AwarenessArticles => Set<AwarenessArticle>();

    public DbSet<FoundReport> FoundReports => Set<FoundReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Province).HasMaxLength(100);
            entity.Property(u => u.Area).HasMaxLength(100);
            entity.Property(u => u.Municipality).HasMaxLength(100);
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
            entity.Property(c => c.LastSeenProvince).IsRequired().HasMaxLength(100);
            entity.Property(c => c.LastSeenDistrict).IsRequired().HasMaxLength(100);
            entity.Property(c => c.LastSeenMunicipality).IsRequired().HasMaxLength(100);
            entity.Property(c => c.LastSeenLocation).HasMaxLength(300);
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

        builder.Entity<Sighting>(entity =>
        {
            entity.ToTable("Sightings");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Province).IsRequired().HasMaxLength(100);
            entity.Property(s => s.District).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Municipality).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Location).HasMaxLength(300);
            entity.Property(s => s.Description).IsRequired().HasMaxLength(2000);
            entity.Property(s => s.PhotoUrl).HasMaxLength(500);
            entity.Property(s => s.ReporterId).HasMaxLength(450);
            entity.Property(s => s.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(s => s.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(s => s.CaseId);

            entity.HasOne(s => s.Case)
                .WithMany(c => c.Sightings)
                .HasForeignKey(s => s.CaseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Reporter)
                .WithMany()
                .HasForeignKey(s => s.ReporterId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Alert>(entity =>
        {
            entity.ToTable("Alerts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Message).IsRequired().HasMaxLength(500);
            entity.Property(a => a.Area).IsRequired().HasMaxLength(100);
            entity.Property(a => a.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(a => a.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.HasIndex(a => a.CaseId);
            entity.HasIndex(a => a.Area);

            entity.HasOne(a => a.Case)
                .WithMany()
                .HasForeignKey(a => a.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AlertSubscription>(entity =>
        {
            entity.ToTable("AlertSubscriptions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.VolunteerId).IsRequired().HasMaxLength(450);
            entity.Property(s => s.Area).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Municipality).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Channel).IsRequired().HasMaxLength(32);
            entity.Property(s => s.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(s => s.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.HasIndex(s => new { s.VolunteerId, s.Area, s.Municipality }).IsUnique();

            entity.HasOne(s => s.Volunteer)
                .WithMany()
                .HasForeignKey(s => s.VolunteerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AwarenessArticle>(entity =>
        {
            entity.ToTable("AwarenessArticles");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Title).IsRequired().HasMaxLength(200);
            entity.Property(a => a.Content).IsRequired().HasMaxLength(20000);
            entity.Property(a => a.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(a => a.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.HasIndex(a => a.PublishedAt);
        });

        builder.Entity<FoundReport>(entity =>
        {
            entity.ToTable("FoundReports");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ContactName).HasMaxLength(100);
            entity.Property(r => r.ContactPhone).HasMaxLength(40);
            entity.Property(r => r.Province).IsRequired().HasMaxLength(100);
            entity.Property(r => r.District).IsRequired().HasMaxLength(100);
            entity.Property(r => r.Municipality).IsRequired().HasMaxLength(100);
            entity.Property(r => r.Location).HasMaxLength(300);
            entity.Property(r => r.Description).IsRequired().HasMaxLength(2000);
            entity.Property(r => r.PhotoUrl).HasMaxLength(500);
            entity.Property(r => r.ReporterId).HasMaxLength(450);
            entity.Property(r => r.CreatedBy).IsRequired().HasMaxLength(450);
            entity.Property(r => r.UpdatedBy).IsRequired().HasMaxLength(450);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(r => r.Status);

            entity.HasOne(r => r.Reporter)
                .WithMany()
                .HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}

