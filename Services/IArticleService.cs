using alzheimer_alert_system.ViewModels.Authority;

namespace alzheimer_alert_system.Services;

public record ArticleResult(bool Succeeded, string Message, int? ArticleId = null);

public interface IArticleService
{
    Task<IReadOnlyList<ArticleListItemViewModel>> ListAsync();

    Task<ArticleFormViewModel?> GetForEditAsync(int id);

    Task<ArticleResult> CreateAsync(ArticleFormViewModel model, string actorId);

    Task<ArticleResult> UpdateAsync(ArticleFormViewModel model, string actorId);

    Task<ArticleResult> PublishAsync(int id, string actorId);

    Task<ArticleResult> UnpublishAsync(int id, string actorId);

    Task<ArticleResult> DeleteAsync(int id, string actorId);
}
