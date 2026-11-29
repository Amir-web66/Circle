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
    // Phase 6/7 : le viewer a-t-il le droit de voir (donc de réagir / commenter) cette publication ?
    Task<bool> CanViewAsync(int postId, string viewerId);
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
        _db.Posts.Remove(p);   // réactions et commentaires supprimés en cascade
        await _db.SaveChangesAsync();
        return (true, paths);
    }

    // Publication + auteur + images + réactions + commentaires (avec leur auteur)
    private IQueryable<Post> WithDetails() =>
        _db.Posts.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Images.OrderBy(i => i.Ordre))
            .Include(p => p.Reactions)
            .Include(p => p.Comments.OrderBy(c => c.DateCreation)).ThenInclude(c => c.Author)
            .AsSplitQuery();

    public async Task<(List<Post> Posts, bool HasMore)> GetFeedAsync(string meId, int page)
    {
        // Ids des profils que je suis (abonnement accepté)
        var suivis = _db.Follows
            .Where(f => f.FollowerId == meId && f.Status == FollowStatus.Accepted)
            .Select(f => f.FolloweeId);

        var list = await WithDetails()
            .Where(p => !p.EstMasque &&
                (p.AuthorId == meId ||
                 (p.Visibility == Visibility.Public && (!p.Author.IsPrivate || suivis.Contains(p.AuthorId))) ||
                 (p.Visibility == Visibility.Abonnes && suivis.Contains(p.AuthorId))))
            .OrderByDescending(p => p.DateCreation).ThenByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)            // un de plus pour savoir s'il y a une page suivante
            .ToListAsync();

        var hasMore = list.Count > PageSize;
        return (list.Take(PageSize).ToList(), hasMore);
    }

    public async Task<List<Post>> GetByUserAsync(string authorId, string viewerId)
    {
        var estMoi = authorId == viewerId;
        var abonne = !estMoi && await _db.Follows.AnyAsync(f =>
            f.FollowerId == viewerId && f.FolloweeId == authorId && f.Status == FollowStatus.Accepted);

        // Profil verrouillé : seuls son propriétaire et ses abonnés acceptés voient ses posts
        if (!estMoi && !abonne)
        {
            var priv = await _db.Users.AnyAsync(u => u.Id == authorId && u.IsPrivate);
            if (priv) return new();
        }

        return await WithDetails()
            .Where(p => p.AuthorId == authorId && !p.EstMasque &&
                        (estMoi || p.Visibility == Visibility.Public ||
                         (abonne && p.Visibility == Visibility.Abonnes)))
            .OrderByDescending(p => p.DateCreation).ThenByDescending(p => p.Id)
            .Take(30)
            .ToListAsync();
    }

    public async Task<bool> CanViewAsync(int postId, string viewerId)
    {
        var p = await _db.Posts.AsNoTracking().Include(x => x.Author)
                               .FirstOrDefaultAsync(x => x.Id == postId);
        if (p == null) return false;
        if (p.AuthorId == viewerId) return true;
        if (p.EstMasque) return false;

        var abonne = await _db.Follows.AnyAsync(f =>
            f.FollowerId == viewerId && f.FolloweeId == p.AuthorId && f.Status == FollowStatus.Accepted);

        return p.Visibility switch
        {
            Visibility.Public => !p.Author.IsPrivate || abonne,
            Visibility.Abonnes => abonne,
            _ => false
        };
    }
}
