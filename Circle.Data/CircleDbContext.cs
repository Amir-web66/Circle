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
    public DbSet<Reaction> Reactions => Set<Reaction>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Follow> Follows => Set<Follow>();
    protected override void OnModelCreating(ModelBuilder b)
    {

        base.OnModelCreating(b);

        // Les liens vers l'utilisateur sont en Restrict pour éviter les "multiple cascade paths" de SQL Server
        b.Entity<Reaction>(e =>
        {
            e.HasIndex(r => new { r.PostId, r.UserId }).IsUnique();   // 1 réaction / user / post
            e.HasOne(r => r.Post).WithMany(p => p.Reactions)
             .HasForeignKey(r => r.PostId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.User).WithMany()
             .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Comment>(e =>
        {
            e.HasIndex(c => c.PostId);
            e.HasOne(c => c.Post).WithMany(p => p.Comments)
             .HasForeignKey(c => c.PostId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Author).WithMany()
             .HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Follow>(e =>
        {
            e.HasIndex(f => new { f.FollowerId, f.FolloweeId }).IsUnique();
            e.HasOne(f => f.Follower).WithMany()
             .HasForeignKey(f => f.FollowerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(f => f.Followee).WithMany()
             .HasForeignKey(f => f.FolloweeId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Follow_PasSoiMeme", "[FollowerId] <> [FolloweeId]"));
        });
    }
}