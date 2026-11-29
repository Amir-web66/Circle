using Circle.Data.Enums;

namespace Circle.Data.Models;

// Phase 7 : abonnement. Follower suit Followee.
// Profil verrouillé -> Status = Pending jusqu'à acceptation par Followee.
public class Follow
{
    public int Id { get; set; }

    public string FollowerId { get; set; } = "";
    public ApplicationUser Follower { get; set; } = null!;

    public string FolloweeId { get; set; } = "";
    public ApplicationUser Followee { get; set; } = null!;

    public FollowStatus Status { get; set; } = FollowStatus.Pending;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}
