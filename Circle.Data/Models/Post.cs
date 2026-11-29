using System.ComponentModel.DataAnnotations;
using Circle.Data.Enums;

namespace Circle.Data.Models;

public class Post
{
    public int Id { get; set; }

    [Required] public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;

    [StringLength(2000)] public string? Contenu { get; set; }
    public Visibility Visibility { get; set; } = Visibility.Public;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public DateTime? DateModif { get; set; }
    public bool EstMasque { get; set; }

    public List<PostImage> Images { get; set; } = new();
    public List<Reaction> Reactions { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
}

public class PostImage
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public Post Post { get; set; } = null!;
    public string Chemin { get; set; } = "";
    public int Ordre { get; set; }
}