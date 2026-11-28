using Circle.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

[Authorize]
public class SearchController : Controller
{
    private readonly IProfileService _profiles;
    private readonly UserManager<ApplicationUser> _userManager;

    public SearchController(IProfileService profiles, UserManager<ApplicationUser> userManager)
    {
        _profiles = profiles;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Query = q;
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return View(new List<ApplicationUser>());

        var results = await _profiles.SearchAsync(q, _userManager.GetUserId(User)!);
        return View(results);
    }
}