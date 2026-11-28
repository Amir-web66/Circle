using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Circle.Data.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(50)] public string Nom { get; set; } = "";
    [StringLength(50)] public string Prenom { get; set; } = "";
    public DateTime DateNaissance { get; set; }
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;

    [StringLength(300)] public string? Bio { get; set; }
    public string? PhotoProfil { get; set; }
    public string? PhotoCouverture { get; set; }

    public bool IsPrivate { get; set; }
    public string? HumeurEmoji { get; set; }
    [StringLength(80)] public string? Humeur { get; set; }
    public DateTime? DerniereActivite { get; set; }
    [StringLength(10)] public string Theme { get; set; } = "light";
}