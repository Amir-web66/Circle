using Circle.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class FollowController : Controller
{
    private readonly IFollowService _follows;
    private readonly UserManager<ApplicationUser> _userManager;

    public FollowController(IFollowService follows, UserManager<ApplicationUser> userManager)
    {
        _follows = follows;
        _userManager = userManager;
    }

    // POST /Follow/Follow?userName=alice  (profil verrouillé -> demande en attente)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Follow(string userName)
    {
        var target = await _userManager.FindByNameAsync(userName);
        if (target == null) return NotFound();

        await _follows.FollowAsync(_userManager.GetUserId(User)!, target.Id);
        return RedirectToAction("Show", "Profile", new { userName = target.UserName });
    }

    // Se désabonner ou annuler sa demande
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unfollow(string userName)
    {
        var target = await _userManager.FindByNameAsync(userName);
        if (target == null) return NotFound();

        await _follows.UnfollowAsync(_userManager.GetUserId(User)!, target.Id);
        return RedirectToAction("Show", "Profile", new { userName = target.UserName });
    }

    // Les demandes reçues (profil verrouillé)
    [HttpGet]
    public async Task<IActionResult> Requests() =>
        View(await _follows.GetPendingRequestsAsync(_userManager.GetUserId(User)!));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        if (!await _follows.AcceptAsync(id, _userManager.GetUserId(User)!)) return Forbid();
        return RedirectToAction(nameof(Requests));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline(int id)
    {
        if (!await _follows.DeclineAsync(id, _userManager.GetUserId(User)!)) return Forbid();
        return RedirectToAction(nameof(Requests));
    }
}
