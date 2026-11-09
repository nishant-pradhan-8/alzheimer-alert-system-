using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Authority;

public class ArticleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a title.")]
    [MaxLength(200)]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the article content.")]
    [MaxLength(20000)]
    [Display(Name = "Content")]
    public string Content { get; set; } = string.Empty;

    public bool IsPublished { get; set; }

    public DateTime? PublishedAt { get; set; }
}
