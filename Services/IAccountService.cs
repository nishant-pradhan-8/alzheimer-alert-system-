using alzheimer_alert_system.ViewModels.Account;

namespace alzheimer_alert_system.Services;

public record AuthResult(bool Succeeded, string Message, string? RedirectArea = null);

public interface IAccountService
{
    Task<AuthResult> RegisterAsync(RegisterViewModel model);
    Task<AuthResult> LoginAsync(LoginViewModel model);
    Task LogoutAsync();
}
