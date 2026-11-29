using Circle.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class CommentController : Controller
{
    private const int MaxTexte = 500;

    private readonly ICommentService _comments;
    private readonly IPostService _posts;
    private readonly UserManager<ApplicationUser> _userManager;

    public CommentController(ICommentService comments, IPostService posts, UserManager<ApplicationUser> userManager)
    {
        _comments = comments;
        _posts = posts;
        _userManager = userManager;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int postId, string? contenu, string? returnUrl)
    {
        var meId = _userManager.GetUserId(User)!;
        if (!await _posts.CanViewAsync(postId, meId)) return Forbid();

        contenu = contenu?.Trim();
        if (string.IsNullOrEmpty(contenu))
            TempData["Error"] = "Le commentaire est vide.";
        else if (contenu.Length > MaxTexte)
            TempData["Error"] = $"Commentaire trop long ({MaxTexte} caractères max).";
        else
            await _comments.AddAsync(postId, meId, contenu);

        return Back(returnUrl, postId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int postId, string? returnUrl)
    {
        var ok = await _comments.DeleteAsync(id, _userManager.GetUserId(User)!);
        if (!ok) return Forbid();
        return Back(returnUrl, postId);
    }

    private IActionResult Back(string? returnUrl, int postId) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl + "#post-" + postId)
                                  : RedirectToAction("Index", "Home");
}
