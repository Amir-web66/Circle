using Circle.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Circle.Data;

public class CircleDbContext : IdentityDbContext<ApplicationUser>
{
    public CircleDbContext(DbContextOptions<CircleDbContext> options)
        : base(options) { }
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostImage> PostImages => Set<PostImage>();
    protected override void OnModelCreating(ModelBuilder b)
    {

        base.OnModelCreating(b);
    }
}