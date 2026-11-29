using System.ComponentModel.DataAnnotations;

namespace Circle.Data.Models;

// Phase 6 : commentaire sur une publication
public class Comment
{
    public int Id { get; set; }

    public int PostId { get; set; }
    public Post Post { get; set; } = null!;

    [Required] public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;

    [Required, StringLength(500)] public string Contenu { get; set; } = "";
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}
