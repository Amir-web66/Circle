using Circle.Data.Enums;
using Circle.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data.Services;

public interface IFollowService
{
    Task<FollowStatus?> GetStatusAsync(string meId, string targetId);
    // Profil verrouillé -> Pending ; sinon Accepted. Null si impossible (soi-même / inconnu).
    Task<FollowStatus?> FollowAsync(string meId, string targetId);
    // Se désabonner ou annuler une demande en attente
    Task UnfollowAsync(string meId, string targetId);
    Task<List<Follow>> GetPendingRequestsAsync(string meId);
    Task<int> CountPendingAsync(string meId);
    Task<bool> AcceptAsync(int followId, string meId);
    Task<bool> DeclineAsync(int followId, string meId);
    Task<(int Followers, int Following)> CountsAsync(string userId);
}

public class FollowService : IFollowService
{
    private readonly CircleDbContext _db;
    public FollowService(CircleDbContext db) => _db = db;

    public async Task<FollowStatus?> GetStatusAsync(string meId, string targetId)
    {
        var f = await _db.Follows.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FollowerId == meId && x.FolloweeId == targetId);
        return f?.Status;
    }

    public async Task<FollowStatus?> FollowAsync(string meId, string targetId)
    {
        if (meId == targetId) return null;
        var target = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetId);
        if (target == null) return null;

        var existing = await _db.Follows
            .FirstOrDefaultAsync(x => x.FollowerId == meId && x.FolloweeId == targetId);
        if (existing != null) return existing.Status;

        var status = target.IsPrivate ? FollowStatus.Pending : FollowStatus.Accepted;
        _db.Follows.Add(new Follow { FollowerId = meId, FolloweeId = targetId, Status = status });
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { }   // double clic : index unique
        return status;
    }

    public async Task UnfollowAsync(string meId, string targetId)
    {
        var f = await _db.Follows
            .FirstOrDefaultAsync(x => x.FollowerId == meId && x.FolloweeId == targetId);
        if (f == null) return;
        _db.Follows.Remove(f);
        await _db.SaveChangesAsync();
    }

    public Task<List<Follow>> GetPendingRequestsAsync(string meId) =>
        _db.Follows.AsNoTracking()
            .Include(f => f.Follower)
            .Where(f => f.FolloweeId == meId && f.Status == FollowStatus.Pending)
            .OrderByDescending(f => f.DateCreation)
            .ToListAsync();

    public Task<int> CountPendingAsync(string meId) =>
        _db.Follows.CountAsync(f => f.FolloweeId == meId && f.Status == FollowStatus.Pending);

    // Seul le destinataire de la demande peut l'accepter / la refuser
    public async Task<bool> AcceptAsync(int followId, string meId)
    {
        var f = await _db.Follows.FirstOrDefaultAsync(x =>
            x.Id == followId && x.FolloweeId == meId && x.Status == FollowStatus.Pending);
        if (f == null) return false;
        f.Status = FollowStatus.Accepted;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeclineAsync(int followId, string meId)
    {
        var f = await _db.Follows.FirstOrDefaultAsync(x =>
            x.Id == followId && x.FolloweeId == meId && x.Status == FollowStatus.Pending);
        if (f == null) return false;
        _db.Follows.Remove(f);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(int Followers, int Following)> CountsAsync(string userId)
    {
        var followers = await _db.Follows.CountAsync(f => f.FolloweeId == userId && f.Status == FollowStatus.Accepted);
        var following = await _db.Follows.CountAsync(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted);
        return (followers, following);
    }
}
