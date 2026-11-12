using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Account;
using Microsoft.AspNetCore.Identity;

namespace alzheimer_alert_system.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAlertService _alerts;
    private readonly IAlertNotifier _notifier;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAlertService alerts,
        IAlertNotifier notifier,
        ILogger<AccountService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _alerts = alerts;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task<AuthResult> RegisterAsync(RegisterViewModel model)
    {
        if (!AppRoles.Registrable.Contains(model.Role, StringComparer.Ordinal))
        {
            return new AuthResult(false, "Choose Caregiver or Volunteer. Authority accounts are created by administrators.");
        }

        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing is not null)
        {
            return new AuthResult(false, "An account with that email already exists.");
        }

        if (!NepalLocationCatalog.TryCanonicalPath(
                model.Province,
                model.Area,
                model.Municipality,
                out var province,
                out var district,
                out var municipality))
        {
            return new AuthResult(false, "Choose a valid province, district, and municipality.");
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber,
            Province = province,
            Area = district,
            Municipality = municipality
        };

        var create = await _userManager.CreateAsync(user, model.Password);
        if (!create.Succeeded)
        {
            var errors = string.Join(" ", create.Errors.Select(e => e.Description));
            return new AuthResult(false, errors);
        }

        await _userManager.AddToRoleAsync(user, model.Role);

        if (string.Equals(model.Role, AppRoles.Volunteer, StringComparison.Ordinal))
        {
            await _alerts.EnsureDefaultSubscriptionAsync(user.Id, user.Area);
        }

        // Caregiver + Volunteer only reach here; SNS confirm email (fire-and-forget).
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await _notifier.SubscribeAsync(user.Email);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        _logger.LogInformation("Registered {Role} user {Email}", model.Role, model.Email);

        return new AuthResult(true, "Welcome. Your account is ready.", model.Role);
    }

    public async Task<AuthResult> LoginAsync(LoginViewModel model)
    {
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            return new AuthResult(false, "Invalid email or password.");
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            var deactivated = user.LockoutEnd.HasValue &&
                              user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1);
            return new AuthResult(
                false,
                deactivated
                    ? "This account has been deactivated. Contact an administrator."
                    : "This account is temporarily locked. Try again later.");
        }

        if (!result.Succeeded)
        {
            return new AuthResult(false, "Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var area = roles.FirstOrDefault(r => AppRoles.All.Contains(r));
        _logger.LogInformation("User {Email} signed in", model.Email);

        return new AuthResult(true, "Signed in.", area);
    }

    public async Task LogoutAsync()
    {
        await _signInManager.SignOutAsync();
    }
}
