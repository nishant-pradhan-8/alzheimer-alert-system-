namespace alzheimer_alert_system.ViewModels.Authority;

public class ArticleListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsPublished { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
