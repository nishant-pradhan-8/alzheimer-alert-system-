namespace alzheimer_alert_system.ViewModels.Authority;

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Area { get; set; }

    public string Role { get; set; } = string.Empty;

    public bool IsDeactivated { get; set; }

    public bool IsSelf { get; set; }

    public ChangeRoleViewModel RoleForm { get; set; } = new();
}
