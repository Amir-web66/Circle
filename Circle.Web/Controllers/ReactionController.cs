using Circle.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class ReactionController : Controller
{
    private readonly IReactionService _reactions;
    private readonly IPostService _posts;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReactionController(IReactionService reactions, IPostService posts, UserManager<ApplicationUser> userManager)
    {
        _reactions = reactions;
        _posts = posts;
        _userManager = userManager;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int postId, ReactionType type, string? returnUrl)
    {
        var meId = _userManager.GetUserId(User)!;
        if (!Enum.IsDefined(typeof(ReactionType), type)) return BadRequest();

        // On ne peut réagir qu'à une publication qu'on a le droit de voir
        if (!await _posts.CanViewAsync(postId, meId)) return Forbid();

        await _reactions.ToggleAsync(postId, meId, type);
        return Back(returnUrl, postId);
    }

    private IActionResult Back(string? returnUrl, int postId) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl + "#post-" + postId)
                                  : RedirectToAction("Index", "Home");
}
