using System.Diagnostics;
using Circle.Data.Services;
using Circle.Web.Models;
using Circle.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Circle.Web.Controllers;

public class HomeController : Controller
{
    private readonly IPostService _posts;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(IPostService posts, UserManager<ApplicationUser> userManager)
    {
        _posts = posts;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int page = 1)
    {
        var vm = new HomeViewModel();

        if (User.Identity?.IsAuthenticated == true)
        {
            page = Math.Max(1, page);
            var (posts, hasMore) = await _posts.GetFeedAsync(_userManager.GetUserId(User)!, page);
            vm.Posts = posts;
            vm.Page = page;
            vm.HasMore = hasMore;
        }
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}