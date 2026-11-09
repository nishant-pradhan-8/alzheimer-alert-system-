using alzheimer_alert_system.Data;
using alzheimer_alert_system.Models;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Repositories;

public class ArticleRepository : IArticleRepository
{
    private readonly ApplicationDbContext _db;

    public ArticleRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AwarenessArticle>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _db.AwarenessArticles
            .AsNoTracking()
            .OrderByDescending(a => a.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.AwarenessArticles
            .AsNoTracking()
            .Where(a => a.PublishedAt != null)
            .OrderByDescending(a => a.PublishedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<AwarenessArticle?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.AwarenessArticles.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<AwarenessArticle?> GetPublishedByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.AwarenessArticles
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.PublishedAt != null, cancellationToken);
    }

    public async Task AddAsync(AwarenessArticle article, CancellationToken cancellationToken = default)
    {
        _db.AwarenessArticles.Add(article);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AwarenessArticle article, CancellationToken cancellationToken = default)
    {
        _db.AwarenessArticles.Update(article);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(AwarenessArticle article, CancellationToken cancellationToken = default)
    {
        _db.AwarenessArticles.Remove(article);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
