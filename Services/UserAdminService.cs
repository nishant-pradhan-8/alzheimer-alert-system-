using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Authority;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Services;

public class UserAdminService : IUserAdminService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<UserAdminService> _logger;

    public UserAdminService(UserManager<ApplicationUser> users, ILogger<UserAdminService> logger)
    {
        _users = users;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UserListItemViewModel>> ListUsersAsync(string actorId)
    {
        var users = await _users.Users
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var items = new List<UserListItemViewModel>(users.Count);
        foreach (var user in users)
        {
            var role = await ResolveRoleAsync(user);
            items.Add(new UserListItemViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Area = user.Area,
                Role = role,
                IsDeactivated = IsDeactivated(user),
                IsSelf = user.Id == actorId,
                RoleForm = new ChangeRoleViewModel
                {
                    UserId = user.Id,
                    Role = role
                }
            });
        }

        return items;
    }

    public async Task<UserAdminResult> DeactivateAsync(string userId, string actorId)
    {
        if (userId == actorId)
        {
            return new UserAdminResult(false, "You cannot deactivate your own account.");
        }

        var user = await _users.FindByIdAsync(userId);
        if (user is null)
        {
            return new UserAdminResult(false, "User not found.");
        }

        if (IsDeactivated(user))
        {
            return new UserAdminResult(false, "This account is already deactivated.");
        }

        if (await IsLastAuthorityAsync(user))
        {
            return new UserAdminResult(false, "Cannot deactivate the last Authority account.");
        }

        // shortcut: far-future lockout = deactivated; swap to IsActive column if audit needs it
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return new UserAdminResult(false, string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        _logger.LogInformation("Authority {ActorId} deactivated user {UserId}", actorId, userId);
        return new UserAdminResult(true, $"{user.FullName} has been deactivated.");
    }

    public async Task<UserAdminResult> ReactivateAsync(string userId, string actorId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
        {
            return new UserAdminResult(false, "User not found.");
        }

        if (!IsDeactivated(user))
        {
            return new UserAdminResult(false, "This account is already active.");
        }

        user.LockoutEnd = null;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return new UserAdminResult(false, string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        _logger.LogInformation("Authority {ActorId} reactivated user {UserId}", actorId, userId);
        return new UserAdminResult(true, $"{user.FullName} has been reactivated.");
    }

    public async Task<UserAdminResult> ChangeRoleAsync(ChangeRoleViewModel model, string actorId)
    {
        if (!AppRoles.All.Contains(model.Role, StringComparer.Ordinal))
        {
            return new UserAdminResult(false, "Choose Caregiver, Volunteer, or Authority.");
        }

        var user = await _users.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return new UserAdminResult(false, "User not found.");
        }

        var currentRole = await ResolveRoleAsync(user);
        if (string.Equals(currentRole, model.Role, StringComparison.Ordinal))
        {
            return new UserAdminResult(false, "That user already has this role.");
        }

        var leavingAuthority =
            string.Equals(currentRole, AppRoles.Authority, StringComparison.Ordinal) &&
            !string.Equals(model.Role, AppRoles.Authority, StringComparison.Ordinal);

        // blocks self-demote when sole Authority as well
        if (leavingAuthority && await CountAuthorityAsync() <= 1)
        {
            return new UserAdminResult(false, "Cannot remove the last Authority role.");
        }

        var existingRoles = await _users.GetRolesAsync(user);
        var appRoles = existingRoles.Where(r => AppRoles.All.Contains(r, StringComparer.Ordinal)).ToList();
        if (appRoles.Count > 0)
        {
            var remove = await _users.RemoveFromRolesAsync(user, appRoles);
            if (!remove.Succeeded)
            {
                return new UserAdminResult(false, string.Join(" ", remove.Errors.Select(e => e.Description)));
            }
        }

        var add = await _users.AddToRoleAsync(user, model.Role);
        if (!add.Succeeded)
        {
            return new UserAdminResult(false, string.Join(" ", add.Errors.Select(e => e.Description)));
        }

        _logger.LogInformation(
            "Authority {ActorId} changed user {UserId} role from {From} to {To}",
            actorId,
            user.Id,
            currentRole,
            model.Role);

        return new UserAdminResult(true, $"{user.FullName} is now {model.Role}.");
    }

    private async Task<string> ResolveRoleAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        return roles.FirstOrDefault(r => AppRoles.All.Contains(r, StringComparer.Ordinal)) ?? "None";
    }

    private async Task<bool> IsLastAuthorityAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        if (!roles.Contains(AppRoles.Authority))
        {
            return false;
        }

        return await CountAuthorityAsync() <= 1;
    }

    private async Task<int> CountAuthorityAsync()
    {
        var authorities = await _users.GetUsersInRoleAsync(AppRoles.Authority);
        return authorities.Count(u => !IsDeactivated(u));
    }

    private static bool IsDeactivated(ApplicationUser user) =>
        user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1);
}
