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

        ApplicationUser? volunteer = null;
        var volunteerPassword = config["Seed:VolunteerPassword"];
        if (!string.IsNullOrWhiteSpace(volunteerPassword))
        {
            volunteer = await EnsureUserAsync(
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
            await SeedDemoSightingsAsync(db, caregiver.Id, volunteer?.Id, logger);
        }

        if (volunteer is not null)
        {
            await SeedVolunteerAlertsAsync(db, caregiver?.Id, volunteer, logger);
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

    private static async Task SeedDemoSightingsAsync(
        ApplicationDbContext db,
        string caregiverId,
        string? volunteerId,
        ILogger logger)
    {
        if (await db.Sightings.AnyAsync())
        {
            return;
        }

        var openCase = await db.MissingCases
            .Include(c => c.Patient)
            .Where(c =>
                c.Patient!.CaregiverId == caregiverId &&
                (c.Status == CaseStatus.Pending || c.Status == CaseStatus.Active))
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (openCase is null)
        {
            var patient = await db.Patients
                .Where(p => p.CaregiverId == caregiverId)
                .OrderBy(p => p.Id)
                .FirstOrDefaultAsync();
            if (patient is null)
            {
                return;
            }

            var now = DateTime.UtcNow;
            openCase = new MissingCase
            {
                PatientId = patient.Id,
                LastSeenLocation = "Near Baneshwor chowk",
                LastSeenTime = now.AddHours(-6),
                Clothing = "Grey sweater, brown trousers",
                Status = CaseStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = caregiverId,
                UpdatedBy = caregiverId,
                Updates =
                [
                    new CaseUpdate
                    {
                        Message = "Reported missing near Baneshwor chowk.",
                        CreatedBy = caregiverId,
                        CreatedAt = now
                    }
                ]
            };
            db.MissingCases.Add(openCase);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded demo pending case {CaseId} for sighting samples", openCase.Id);
        }

        var seenAt = DateTime.UtcNow.AddHours(-2);
        var createdBy = volunteerId ?? "seed-demo";
        db.Sightings.AddRange(
            new Sighting
            {
                CaseId = openCase.Id,
                ReporterId = volunteerId,
                Location = "Tea shop near Old Baneshwor",
                Description = "Elderly man matching the description sat alone for a few minutes, then walked toward the temple road.",
                PhotoUrl = "/demo/sightings/seed-1.jpg",
                SeenAt = seenAt,
                Status = SightingStatus.Pending,
                CreatedAt = seenAt,
                UpdatedAt = seenAt,
                CreatedBy = createdBy,
                UpdatedBy = createdBy
            },
            new Sighting
            {
                CaseId = openCase.Id,
                ReporterId = null,
                Location = "Bus stop on Tinkune road",
                Description = "Passerby said someone asked for directions to Pashupatinath and seemed confused.",
                PhotoUrl = null,
                SeenAt = seenAt.AddMinutes(-40),
                Status = SightingStatus.Pending,
                CreatedAt = seenAt.AddMinutes(-35),
                UpdatedAt = seenAt.AddMinutes(-35),
                CreatedBy = "seed-demo",
                UpdatedBy = "seed-demo"
            });

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded 2 demo sightings on case {CaseId}", openCase.Id);
    }

    private static async Task SeedVolunteerAlertsAsync(
        ApplicationDbContext db,
        string? caregiverId,
        ApplicationUser volunteer,
        ILogger logger)
    {
        var area = string.IsNullOrWhiteSpace(volunteer.Area)
            ? AlertAreas.Unspecified
            : volunteer.Area.Trim();

        if (!string.Equals(area, AlertAreas.Unspecified, StringComparison.OrdinalIgnoreCase) &&
            !await db.AlertSubscriptions.AnyAsync(s => s.VolunteerId == volunteer.Id))
        {
            var now = DateTime.UtcNow;
            db.AlertSubscriptions.Add(new AlertSubscription
            {
                VolunteerId = volunteer.Id,
                Area = area,
                Channel = AlertChannels.Email,
                IsEnabled = true,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = volunteer.Id,
                UpdatedBy = volunteer.Id
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded alert subscription for volunteer {VolunteerId} in {Area}", volunteer.Id, area);
        }

        if (await db.Alerts.AnyAsync())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(caregiverId))
        {
            return;
        }

        var openCase = await db.MissingCases
            .Include(c => c.Patient)
            .Where(c =>
                c.Patient!.CaregiverId == caregiverId &&
                (c.Status == CaseStatus.Pending || c.Status == CaseStatus.Active))
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (openCase?.Patient is null)
        {
            return;
        }

        var sentAt = DateTime.UtcNow.AddHours(-5);
        db.Alerts.Add(new Alert
        {
            CaseId = openCase.Id,
            Area = area,
            Message = $"{openCase.Patient.Name} was reported missing near {openCase.LastSeenLocation}.",
            SentAt = sentAt,
            CreatedAt = sentAt,
            UpdatedAt = sentAt,
            CreatedBy = caregiverId,
            UpdatedBy = caregiverId
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded demo alert for case {CaseId} in {Area}", openCase.Id, area);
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
