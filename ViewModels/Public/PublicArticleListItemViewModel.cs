namespace alzheimer_alert_system.ViewModels.Public;

public class PublicArticleListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime PublishedAt { get; set; }

    public string Excerpt { get; set; } = string.Empty;
}
