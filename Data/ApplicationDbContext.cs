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
    }
}
