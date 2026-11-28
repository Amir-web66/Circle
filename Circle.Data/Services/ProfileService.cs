using Circle.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data.Services;

public interface IProfileService
{
    Task<ApplicationUser?> GetByUserNameAsync(string userName);
    Task<List<ApplicationUser>> SearchAsync(string term, string currentUserId);
    Task UpdateAsync(ApplicationUser user);
}

public class ProfileService : IProfileService
{
    private readonly CircleDbContext _db;
    public ProfileService(CircleDbContext db) => _db = db;

    public Task<ApplicationUser?> GetByUserNameAsync(string userName) =>
        _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName);

    public Task<List<ApplicationUser>> SearchAsync(string term, string currentUserId)
    {
        term = term.Trim();
        return _db.Users.AsNoTracking()
            .Where(u => u.Id != currentUserId &&
                (u.UserName!.Contains(term) || u.Nom.Contains(term) || u.Prenom.Contains(term)))
            .OrderBy(u => u.UserName)
            .Take(30)
            .ToListAsync();
    }

    public async Task UpdateAsync(ApplicationUser user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }
}