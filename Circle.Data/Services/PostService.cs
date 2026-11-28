using Circle.Data.Enums;
using Circle.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data.Services;

public interface IPostService
{
    Task<Post> CreateAsync(string authorId, string? contenu, List<string> imagePaths);
    Task<Post?> GetOwnedAsync(int id, string userId);
    Task<bool> UpdateAsync(int id, string userId, string? contenu);
    Task<(bool Ok, List<string> ImagePaths)> DeleteAsync(int id, string userId);
    Task<(List<Post> Posts, bool HasMore)> GetFeedAsync(string meId, int page);
    Task<List<Post>> GetByUserAsync(string authorId, string viewerId);
}

public class PostService : IPostService
{
    private const int PageSize = 10;
    private readonly CircleDbContext _db;
    public PostService(CircleDbContext db) => _db = db;

    public async Task<Post> CreateAsync(string authorId, string? contenu, List<string> imagePaths)
    {
        var post = new Post { AuthorId = authorId, Contenu = contenu };
        for (int i = 0; i < imagePaths.Count; i++)
            post.Images.Add(new PostImage { Chemin = imagePaths[i], Ordre = i });

        _db.Posts.Add(post);
        await _db.SaveChangesAsync();
        return post;
    }

    // Retourne le post seulement si c'est le sien (règle RG7)
    public Task<Post?> GetOwnedAsync(int id, string userId) =>
        _db.Posts.Include(p => p.Images)
                 .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId);

    public async Task<bool> UpdateAsync(int id, string userId, string? contenu)
    {
        var p = await _db.Posts.FirstOrDefaultAsync(x => x.Id == id && x.AuthorId == userId);
        if (p == null) return false;
        p.Contenu = contenu;
        p.DateModif = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Ok, List<string> ImagePaths)> DeleteAsync(int id, string userId)
    {
        var p = await _db.Posts.Include(x => x.Images)
                               .FirstOrDefaultAsync(x => x.Id == id && x.AuthorId == userId);
        if (p == null) return (false, new());

        var paths = p.Images.Select(i => i.Chemin).ToList();
        _db.Posts.Remove(p);
        await _db.SaveChangesAsync();
        return (true, paths);
    }

    public async Task<(List<Post> Posts, bool HasMore)> GetFeedAsync(string meId, int page)
    {
        var list = await _db.Posts.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Images.OrderBy(i => i.Ordre))
            .Where(p => !p.EstMasque &&
                (p.AuthorId == meId ||
                 (p.Visibility == Visibility.Public && !p.Author.IsPrivate)))
            .OrderByDescending(p => p.DateCreation)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)            // un de plus pour savoir s'il y a une page suivante
            .ToListAsync();

        var hasMore = list.Count > PageSize;
        return (list.Take(PageSize).ToList(), hasMore);
    }

    public async Task<List<Post>> GetByUserAsync(string authorId, string viewerId)
    {
        // Profil verrouillé : personne d'autre que son propriétaire ne voit ses posts
        if (authorId != viewerId)
        {
            var priv = await _db.Users.AnyAsync(u => u.Id == authorId && u.IsPrivate);
            if (priv) return new();
        }

        return await _db.Posts.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Images.OrderBy(i => i.Ordre))
            .Where(p => p.AuthorId == authorId && !p.EstMasque &&
                        (authorId == viewerId || p.Visibility == Visibility.Public))
            .OrderByDescending(p => p.DateCreation)
            .Take(30)
            .ToListAsync();
    }
}