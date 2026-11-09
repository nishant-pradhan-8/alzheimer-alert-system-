using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Authority;

namespace alzheimer_alert_system.Services;

public class ArticleService : IArticleService
{
    private readonly IArticleRepository _articles;
    private readonly ILogger<ArticleService> _logger;

    public ArticleService(IArticleRepository articles, ILogger<ArticleService> logger)
    {
        _articles = articles;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ArticleListItemViewModel>> ListAsync()
    {
        var articles = await _articles.ListAsync();
        return articles.Select(ToListItem).ToList();
    }

    public async Task<ArticleFormViewModel?> GetForEditAsync(int id)
    {
        var article = await _articles.GetByIdAsync(id);
        return article is null ? null : ToForm(article);
    }

    public async Task<ArticleResult> CreateAsync(ArticleFormViewModel model, string actorId)
    {
        var title = model.Title.Trim();
        var content = model.Content.Trim();
        if (title.Length == 0 || content.Length == 0)
        {
            return new ArticleResult(false, "Title and content are required.");
        }

        var now = DateTime.UtcNow;
        var article = new AwarenessArticle
        {
            Title = title,
            Content = content,
            PublishedAt = null,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = actorId,
            UpdatedBy = actorId
        };

        await _articles.AddAsync(article);
        _logger.LogInformation("Authority {ActorId} created article {ArticleId}", actorId, article.Id);
        return new ArticleResult(true, "Draft article saved.", article.Id);
    }

    public async Task<ArticleResult> UpdateAsync(ArticleFormViewModel model, string actorId)
    {
        var article = await _articles.GetByIdAsync(model.Id);
        if (article is null)
        {
            return new ArticleResult(false, "Article not found.");
        }

        var title = model.Title.Trim();
        var content = model.Content.Trim();
        if (title.Length == 0 || content.Length == 0)
        {
            return new ArticleResult(false, "Title and content are required.");
        }

        article.Title = title;
        article.Content = content;
        article.UpdatedAt = DateTime.UtcNow;
        article.UpdatedBy = actorId;
        await _articles.UpdateAsync(article);

        _logger.LogInformation("Authority {ActorId} updated article {ArticleId}", actorId, article.Id);
        return new ArticleResult(true, "Article updated.", article.Id);
    }

    public async Task<ArticleResult> PublishAsync(int id, string actorId)
    {
        var article = await _articles.GetByIdAsync(id);
        if (article is null)
        {
            return new ArticleResult(false, "Article not found.");
        }

        if (article.PublishedAt.HasValue)
        {
            return new ArticleResult(false, "This article is already published.", article.Id);
        }

        var now = DateTime.UtcNow;
        article.PublishedAt = now;
        article.UpdatedAt = now;
        article.UpdatedBy = actorId;
        await _articles.UpdateAsync(article);

        _logger.LogInformation("Authority {ActorId} published article {ArticleId}", actorId, id);
        return new ArticleResult(true, "Article published.", article.Id);
    }

    public async Task<ArticleResult> UnpublishAsync(int id, string actorId)
    {
        var article = await _articles.GetByIdAsync(id);
        if (article is null)
        {
            return new ArticleResult(false, "Article not found.");
        }

        if (!article.PublishedAt.HasValue)
        {
            return new ArticleResult(false, "This article is already a draft.", article.Id);
        }

        article.PublishedAt = null;
        article.UpdatedAt = DateTime.UtcNow;
        article.UpdatedBy = actorId;
        await _articles.UpdateAsync(article);

        _logger.LogInformation("Authority {ActorId} unpublished article {ArticleId}", actorId, id);
        return new ArticleResult(true, "Article moved back to draft.", article.Id);
    }

    public async Task<ArticleResult> DeleteAsync(int id, string actorId)
    {
        var article = await _articles.GetByIdAsync(id);
        if (article is null)
        {
            return new ArticleResult(false, "Article not found.");
        }

        await _articles.DeleteAsync(article);
        _logger.LogInformation("Authority {ActorId} deleted article {ArticleId}", actorId, id);
        return new ArticleResult(true, "Article deleted.");
    }

    private static ArticleListItemViewModel ToListItem(AwarenessArticle article) =>
        new()
        {
            Id = article.Id,
            Title = article.Title,
            IsPublished = article.PublishedAt.HasValue,
            PublishedAt = article.PublishedAt,
            UpdatedAt = article.UpdatedAt
        };

    private static ArticleFormViewModel ToForm(AwarenessArticle article) =>
        new()
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            IsPublished = article.PublishedAt.HasValue,
            PublishedAt = article.PublishedAt
        };
}
