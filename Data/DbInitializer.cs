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

        ApplicationUser? authority = null;
        var adminEmail = config["Seed:AdminEmail"] ?? "admin@safereturn.local";
        var adminPassword = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Seed:AdminPassword is not set; skipping Authority admin seed");
        }
        else
        {
            authority = await EnsureUserAsync(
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

        if (authority is not null)
        {
            await SeedArticlesAsync(db, authority.Id, logger);
        }
    }

    private static async Task SeedArticlesAsync(ApplicationDbContext db, string authorityId, ILogger logger)
    {
        if (await db.AwarenessArticles.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.AwarenessArticles.AddRange(
            new AwarenessArticle
            {
               Title = "What to do if someone with Alzheimer's goes missing",
               Content =
                 "If a person with Alzheimer's goes missing, stay calm and act quickly. People with Alzheimer's may become confused, forget familiar places, or wander away without realizing where they are going. Start by checking nearby familiar places such as temples, tea shops, parks, neighbors' homes, and routes they usually walk. Contact family members, friends, neighbors, and people who regularly interact with the person to ask whether they have seen them. Inform the local police or emergency services immediately and provide the person's recent photograph, name, age, physical appearance, and last known location. File a missing-person report in SafeReturn so nearby volunteers can receive the alert and help search for the person. Share accurate details about the person's clothing, any medical identification, and other important information that may help people recognize them. Keep recent photographs, clothing descriptions, and emergency contact numbers prepared in advance. Once the person is found, ensure they are safe, provide reassurance, and seek medical attention if needed. Taking quick action, informing the right people, and using SafeReturn can help improve the chances of finding a missing person safely.",
                PublishedAt = now.AddDays(-3),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3),
                CreatedBy = authorityId,
                UpdatedBy = authorityId
            },
            new AwarenessArticle
            {
                Title = "Draft: Neighbourhood watch tips for volunteers",
                Content =
                    "Watch for people who look lost near busy roads and junctions. Approach calmly, ask if they need help getting home, " +
                    "and submit a sighting with the exact place and time. Do not chase or restrain anyone — stay with them if it is safe " +
                    "and wait for caregivers or authorities.",
                PublishedAt = null,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1),
                CreatedBy = authorityId,
                UpdatedBy = authorityId
            });

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded sample awareness articles");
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
                PhotoUrl = null,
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
                PhotoUrl = null,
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
                LastSeenProvince = "Bagmati",
                LastSeenDistrict = "Kathmandu",
                LastSeenMunicipality = "Kathmandu",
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
                        Message = "Reported missing near Kathmandu, Kathmandu, Bagmati — Near Baneshwor chowk.",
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
                Province = "Bagmati",
                District = "Kathmandu",
                Municipality = "Kathmandu",
                Location = "Tea shop near Old Baneshwor",
                Description = "Elderly man matching the description sat alone for a few minutes, then walked toward the temple road.",
                PhotoUrl = null,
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
                Province = "Bagmati",
                District = "Kathmandu",
                Municipality = "Kathmandu",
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
                Municipality = string.Empty,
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

        // Pending cases stay alert-free for Authority review; volunteer demo needs an Active case.
        var activeCase = await db.MissingCases
            .Include(c => c.Patient)
            .Where(c => c.Patient!.CaregiverId == caregiverId && c.Status == CaseStatus.Active)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (activeCase is null)
        {
            var freePatient = await db.Patients
                .Where(p => p.CaregiverId == caregiverId)
                .Where(p => !db.MissingCases.Any(c =>
                    c.PatientId == p.Id &&
                    (c.Status == CaseStatus.Pending || c.Status == CaseStatus.Active)))
                .OrderBy(p => p.Id)
                .FirstOrDefaultAsync();

            if (freePatient is null)
            {
                logger.LogInformation("No free patient for Active alert seed; Authority can approve the Pending case");
                return;
            }

            var now = DateTime.UtcNow;
            activeCase = new MissingCase
            {
                PatientId = freePatient.Id,
                LastSeenProvince = "Bagmati",
                LastSeenDistrict = "Kathmandu",
                LastSeenMunicipality = "Kathmandu",
                LastSeenLocation = "Near Patan Durbar Square",
                LastSeenTime = now.AddHours(-8),
                Clothing = "Maroon shawl, dark skirt",
                Status = CaseStatus.Active,
                CreatedAt = now.AddHours(-7),
                UpdatedAt = now.AddHours(-6),
                CreatedBy = caregiverId,
                UpdatedBy = caregiverId,
                Updates =
                [
                    new CaseUpdate
                    {
                        Message = "Reported missing near Kathmandu, Kathmandu, Bagmati — Near Patan Durbar Square.",
                        CreatedBy = caregiverId,
                        CreatedAt = now.AddHours(-7)
                    },
                    new CaseUpdate
                    {
                        Message = "Authority approved this missing person report. Alert released.",
                        CreatedBy = caregiverId,
                        CreatedAt = now.AddHours(-6)
                    }
                ]
            };
            db.MissingCases.Add(activeCase);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded demo Active case {CaseId} for volunteer alerts", activeCase.Id);
            activeCase.Patient = freePatient;
        }

        if (activeCase.Patient is null)
        {
            return;
        }

        var alertArea = string.IsNullOrWhiteSpace(activeCase.LastSeenDistrict)
            ? area
            : activeCase.LastSeenDistrict.Trim();
        var sentAt = DateTime.UtcNow.AddHours(-5);
        db.Alerts.Add(new Alert
        {
            CaseId = activeCase.Id,
            Area = alertArea,
            Message = $"{activeCase.Patient.Name} was reported missing near {Helpers.NepalLocationCatalog.FormatCase(activeCase)}.",
            SentAt = sentAt,
            CreatedAt = sentAt,
            UpdatedAt = sentAt,
            CreatedBy = caregiverId,
            UpdatedBy = caregiverId
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded demo alert for case {CaseId} in {Area}", activeCase.Id, alertArea);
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
            Province = string.Equals(area, "Central", StringComparison.OrdinalIgnoreCase) ? null : "Bagmati",
            Area = area,
            Municipality = string.Equals(area, "Kathmandu", StringComparison.OrdinalIgnoreCase) ? "Kathmandu" : null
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
