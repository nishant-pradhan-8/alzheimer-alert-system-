using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public enum Gender
{
    Female = 0,
    Male = 1,
    Other = 2,
    [Display(Name = "Prefer not to say")]
    PreferNotToSay = 3
}
