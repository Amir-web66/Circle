using Circle.Data.Enums;

namespace Circle.Data.Models;

// Phase 6 : une seule réaction par utilisateur et par publication (index unique)
public class Reaction
{
    public int Id { get; set; }

    public int PostId { get; set; }
    public Post Post { get; set; } = null!;

    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    public ReactionType Type { get; set; } = ReactionType.Like;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}
