using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicContactsViewModel
{
    public IReadOnlyList<PublicEmergencyContactItem> Contacts { get; set; } = [];
}
