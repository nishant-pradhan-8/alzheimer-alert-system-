using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface IArticleRepository
{
    Task<IReadOnlyList<AwarenessArticle>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(CancellationToken cancellationToken = default);

    Task<AwarenessArticle?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<AwarenessArticle?> GetPublishedByIdAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(AwarenessArticle article, CancellationToken cancellationToken = default);

    Task UpdateAsync(AwarenessArticle article, CancellationToken cancellationToken = default);

    Task DeleteAsync(AwarenessArticle article, CancellationToken cancellationToken = default);
}
