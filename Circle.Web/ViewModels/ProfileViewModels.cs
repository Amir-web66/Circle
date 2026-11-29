using System.ComponentModel.DataAnnotations;
using Circle.Data.Models;

namespace Circle.Web.ViewModels;

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public bool EstMoi { get; set; }
    public bool PeutVoirPosts { get; set; }
    public List<Post> Posts { get; set; } = new();

    // Phase 7 : abonnements
    public FollowStatus? Follow { get; set; }     // mon statut envers ce profil (null = je ne le suis pas)
    public int Followers { get; set; }
    public int Following { get; set; }
    public int DemandesEnAttente { get; set; }     // visible seulement sur mon profil
}

public class EditProfileViewModel
{
    [Required, StringLength(50)] public string Nom { get; set; } = "";
    [Required, StringLength(50)] public string Prenom { get; set; } = "";
    [StringLength(300)] public string? Bio { get; set; }
    [StringLength(10)] public string? HumeurEmoji { get; set; }
    [StringLength(80)] public string? Humeur { get; set; }
    public bool IsPrivate { get; set; }

    public string? PhotoProfilActuelle { get; set; }
    public string? PhotoCouvertureActuelle { get; set; }
}