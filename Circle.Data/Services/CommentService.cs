using Circle.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data.Services;

public interface ICommentService
{
    Task<Comment> AddAsync(int postId, string authorId, string contenu);
    // Autorisé pour l'auteur du commentaire ou l'auteur de la publication
    Task<bool> DeleteAsync(int commentId, string userId);
}

public class CommentService : ICommentService
{
    private readonly CircleDbContext _db;
    public CommentService(CircleDbContext db) => _db = db;

    public async Task<Comment> AddAsync(int postId, string authorId, string contenu)
    {
        var c = new Comment { PostId = postId, AuthorId = authorId, Contenu = contenu };
        _db.Comments.Add(c);
        await _db.SaveChangesAsync();
        return c;
    }

    public async Task<bool> DeleteAsync(int commentId, string userId)
    {
        var c = await _db.Comments.Include(x => x.Post)
                          .FirstOrDefaultAsync(x => x.Id == commentId);
        if (c == null) return false;
        if (c.AuthorId != userId && c.Post.AuthorId != userId) return false;

        _db.Comments.Remove(c);
        await _db.SaveChangesAsync();
        return true;
    }
}
