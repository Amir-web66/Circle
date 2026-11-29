using Circle.Data.Services;
using Circle.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProfileService _profiles;
    private readonly IWebHostEnvironment _env;
    private readonly IPostService _posts;
    private readonly IFollowService _follows;

    public ProfileController(UserManager<ApplicationUser> userManager,
                             IProfileService profiles, IPostService posts, IFollowService follows, IWebHostEnvironment env)
    {
        _userManager = userManager;
        _profiles = profiles;
        _posts = posts;
        _follows = follows;
        _env = env;
    }

    


    // /Profile  -> redirige vers mon propre profil
    public async Task<IActionResult> Index()
    {
        var me = await _userManager.GetUserAsync(User);
        if (me == null) return Challenge();
        return RedirectToAction(nameof(Show), new { userName = me.UserName });
    }

    // /u/alice
    [HttpGet("u/{userName}")]
    public async Task<IActionResult> Show(string userName)
    {
        var user = await _profiles.GetByUserNameAsync(userName);
        if (user == null) return NotFound();

        var meId = _userManager.GetUserId(User);
        var estMoi = user.Id == meId;

        var status = estMoi ? null : await _follows.GetStatusAsync(meId!, user.Id);
        var (followers, following) = await _follows.CountsAsync(user.Id);

        var vm = new ProfileViewModel
        {
            User = user,
            EstMoi = estMoi,
            Follow = status,
            Followers = followers,
            Following = following,
            DemandesEnAttente = estMoi ? await _follows.CountPendingAsync(user.Id) : 0,
            // Profil verrouillé = posts cachés, sauf pour moi et mes abonnés acceptés
            PeutVoirPosts = estMoi || !user.IsPrivate || status == FollowStatus.Accepted
        };
        if (vm.PeutVoirPosts)
            vm.Posts = await _posts.GetByUserAsync(user.Id, meId!);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var me = await _userManager.GetUserAsync(User);
        if (me == null) return Challenge();

        return View(new EditProfileViewModel
        {
            Nom = me.Nom,
            Prenom = me.Prenom,
            Bio = me.Bio,
            HumeurEmoji = me.HumeurEmoji,
            Humeur = me.Humeur,
            IsPrivate = me.IsPrivate,
            PhotoProfilActuelle = me.PhotoProfil,
            PhotoCouvertureActuelle = me.PhotoCouverture
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditProfileViewModel vm, IFormFile? photo, IFormFile? couverture)
    {
        var me = await _userManager.GetUserAsync(User);
        if (me == null) return Challenge();

        vm.PhotoProfilActuelle = me.PhotoProfil;
        vm.PhotoCouvertureActuelle = me.PhotoCouverture;
        if (!ModelState.IsValid) return View(vm);

        var (pathPhoto, errPhoto) = await SaveImageAsync(photo, "profiles");
        var (pathCover, errCover) = await SaveImageAsync(couverture, "covers");
        if (errPhoto != null || errCover != null)
        {
            ModelState.AddModelError("", errPhoto ?? errCover!);
            return View(vm);
        }

        me.Nom = vm.Nom;
        me.Prenom = vm.Prenom;
        me.Bio = vm.Bio;
        me.HumeurEmoji = vm.HumeurEmoji;
        me.Humeur = vm.Humeur;
        me.IsPrivate = vm.IsPrivate;
        if (pathPhoto != null) me.PhotoProfil = pathPhoto;
        if (pathCover != null) me.PhotoCouverture = pathCover;

        await _profiles.UpdateAsync(me);
        return RedirectToAction(nameof(Show), new { userName = me.UserName });
    }

    // Règle RG8 : jpg/png/webp, 2 Mo max, nom GUID
    private async Task<(string? path, string? error)> SaveImageAsync(IFormFile? file, string folderName)
    {
        if (file == null || file.Length == 0) return (null, null);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowed.Contains(ext) || file.Length > 2 * 1024 * 1024)
            return (null, "Image invalide (jpg, png, webp, 2 Mo max).");

        var folder = Path.Combine(_env.WebRootPath, "uploads", folderName);
        Directory.CreateDirectory(folder);

        var fileName = Guid.NewGuid() + ext;
        using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/uploads/{folderName}/{fileName}", null);
    }
}