using Circle.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class PostController : Controller
{
    private const int MaxImages = 4;
    private const int MaxTexte = 2000;

    private readonly IPostService _posts;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public PostController(IPostService posts, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
    {
        _posts = posts;
        _userManager = userManager;
        _env = env;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? contenu, List<IFormFile>? images, string? returnUrl)
    {
        var meId = _userManager.GetUserId(User)!;
        contenu = contenu?.Trim();
        var files = (images ?? new()).Where(f => f.Length > 0).ToList();

        string? error = null;
        if (string.IsNullOrEmpty(contenu) && files.Count == 0)
            error = "Écrivez quelque chose ou ajoutez une photo.";
        else if (contenu != null && contenu.Length > MaxTexte)
            error = $"Texte trop long ({MaxTexte} caractères max).";
        else if (files.Count > MaxImages)
            error = $"{MaxImages} photos maximum.";
        else if (files.Any(f => !IsValidImage(f)))
            error = "Image invalide (jpg, png, webp, 2 Mo max).";

        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectBack(returnUrl);
        }

        var paths = new List<string>();
        foreach (var f in files) paths.Add(await SaveImageAsync(f));

        await _posts.CreateAsync(meId, contenu, paths);
        return RedirectBack(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var post = await _posts.GetOwnedAsync(id, _userManager.GetUserId(User)!);
        if (post == null) return Forbid();
        return View(post);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string? contenu)
    {
        var meId = _userManager.GetUserId(User)!;
        var post = await _posts.GetOwnedAsync(id, meId);
        if (post == null) return Forbid();

        contenu = contenu?.Trim();
        if (string.IsNullOrEmpty(contenu) && post.Images.Count == 0)
            ModelState.AddModelError("", "Une publication sans photo doit avoir du texte.");
        else if (contenu != null && contenu.Length > MaxTexte)
            ModelState.AddModelError("", $"Texte trop long ({MaxTexte} caractères max).");

        if (!ModelState.IsValid)
        {
            post.Contenu = contenu;
            return View(post);
        }

        await _posts.UpdateAsync(id, meId, contenu);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var (ok, paths) = await _posts.DeleteAsync(id, _userManager.GetUserId(User)!);
        if (!ok) return Forbid();

        foreach (var p in paths) DeleteFile(p);
        return RedirectBack(returnUrl);
    }

    // ---------- Aides ----------
    private IActionResult RedirectBack(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");

    // Règle RG8 : jpg/png/webp, 2 Mo max
    private static bool IsValidImage(IFormFile f)
    {
        var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
        return new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(ext) && f.Length <= 2 * 1024 * 1024;
    }

    private async Task<string> SaveImageAsync(IFormFile f)
    {
        var folder = Path.Combine(_env.WebRootPath, "uploads", "posts");
        Directory.CreateDirectory(folder);

        var name = Guid.NewGuid() + Path.GetExtension(f.FileName).ToLowerInvariant();
        using var stream = new FileStream(Path.Combine(folder, name), FileMode.Create);
        await f.CopyToAsync(stream);
        return "/uploads/posts/" + name;
    }

    private void DeleteFile(string webPath)
    {
        // ytfas5 que dans uploads/posts
        if (!webPath.StartsWith("/uploads/posts/")) return;
        var full = Path.Combine(_env.WebRootPath, webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
}