using Circle.Data.Enums;
using Circle.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data.Services;

public interface IReactionService
{
    // Même réaction -> retirée ; autre réaction -> remplacée ; aucune -> ajoutée.
    // Retourne la réaction finale (null si retirée).
    Task<ReactionType?> ToggleAsync(int postId, string userId, ReactionType type);
}

public class ReactionService : IReactionService
{
    private readonly CircleDbContext _db;
    public ReactionService(CircleDbContext db) => _db = db;

    public async Task<ReactionType?> ToggleAsync(int postId, string userId, ReactionType type)
    {
        var existing = await _db.Reactions
            .FirstOrDefaultAsync(r => r.PostId == postId && r.UserId == userId);

        ReactionType? result;
        if (existing == null)
        {
            _db.Reactions.Add(new Reaction { PostId = postId, UserId = userId, Type = type });
            result = type;
        }
        else if (existing.Type == type)
        {
            _db.Reactions.Remove(existing);
            result = null;
        }
        else
        {
            existing.Type = type;
            existing.DateCreation = DateTime.UtcNow;
            result = type;
        }

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { /* double clic : l'index unique a protégé la règle */ }
        return result;
    }
}
