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

        var caregiverPassword = config["Seed:CaregiverPassword"];
        if (!string.IsNullOrWhiteSpace(caregiverPassword))
        {
            await EnsureUserAsync(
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
    }

    private static async Task EnsureUserAsync(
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
            return;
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
            return;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} user {Email}", role, email);
    }
}
