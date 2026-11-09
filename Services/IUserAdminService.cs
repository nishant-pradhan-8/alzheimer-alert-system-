using alzheimer_alert_system.ViewModels.Authority;

namespace alzheimer_alert_system.Services;

public record UserAdminResult(bool Succeeded, string Message);

public interface IUserAdminService
{
    Task<IReadOnlyList<UserListItemViewModel>> ListUsersAsync(string actorId);

    Task<UserAdminResult> DeactivateAsync(string userId, string actorId);

    Task<UserAdminResult> ReactivateAsync(string userId, string actorId);

    Task<UserAdminResult> ChangeRoleAsync(ChangeRoleViewModel model, string actorId);
}
