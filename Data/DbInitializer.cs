using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Seeded role {Role}", role);
            }
        }

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@safereturn.local";
        var adminPassword = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Seed:AdminPassword is not set; skipping Authority admin seed");
        }
        else
        {
            await EnsureUserAsync(
                userManager,
                logger,
                email: adminEmail,
                fullName: "System Authority",
                area: "Central",
                password: adminPassword,
                role: AppRoles.Authority);
        }

        ApplicationUser? caregiver = null;
        var caregiverPassword = config["Seed:CaregiverPassword"];
        if (!string.IsNullOrWhiteSpace(caregiverPassword))
        {
            caregiver = await EnsureUserAsync(
                userManager,
                logger,
                email: config["Seed:CaregiverEmail"] ?? "caregiver@safereturn.local",
                fullName: "Sample Caregiver",
                area: "Kathmandu",
                password: caregiverPassword,
                role: AppRoles.Caregiver);
        }

        var volunteerPassword = config["Seed:VolunteerPassword"];
        if (!string.IsNullOrWhiteSpace(volunteerPassword))
        {
            await EnsureUserAsync(
                userManager,
                logger,
                email: config["Seed:VolunteerEmail"] ?? "volunteer@safereturn.local",
                fullName: "Sample Volunteer",
                area: "Kathmandu",
                password: volunteerPassword,
                role: AppRoles.Volunteer);
        }

        if (caregiver is not null)
        {
            await SeedPatientsAsync(db, caregiver.Id, logger);
        }
    }

    private static async Task SeedPatientsAsync(ApplicationDbContext db, string caregiverId, ILogger logger)
    {
        if (await db.Patients.AnyAsync(p => p.CaregiverId == caregiverId))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var patients = new[]
        {
            new Patient
            {
                CaregiverId = caregiverId,
                Name = "Hari Bahadur Thapa",
                Age = 72,
                Gender = Gender.Male,
                PhotoUrl = "/demo/patients/seed-hari.jpg",
                MedicalNotes = "Early-stage Alzheimer's. Takes donepezil in the morning.",
                FamiliarPlaces = "Pashupatinath temple, local tea shop near Baneshwor",
                EmergencyContact = "Sita Thapa — 9800000001",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = caregiverId,
                UpdatedBy = caregiverId
            },
            new Patient
            {
                CaregiverId = caregiverId,
                Name = "Kamala Devi Shrestha",
                Age = 68,
                Gender = Gender.Female,
                PhotoUrl = "/demo/patients/seed-kamala.jpg",
                MedicalNotes = "Gets disoriented near busy roads. Wears a silver bracelet.",
                FamiliarPlaces = "Patan Durbar Square, neighborhood park",
                EmergencyContact = "Ramesh Shrestha — 9800000002",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = caregiverId,
                UpdatedBy = caregiverId
            }
        };

        db.Patients.AddRange(patients);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} sample patients for caregiver {CaregiverId}", patients.Length, caregiverId);
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger,
        string email,
        string fullName,
        string area,
        string password,
        string role)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Area = area
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError(
                "Failed to seed user {Email}: {Errors}",
                email,
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return null;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} user {Email}", role, email);
        return user;
    }
}
