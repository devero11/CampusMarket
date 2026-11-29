using CampusMarket.Data;
using CampusMarket.Models;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IWebHostEnvironment _env;
    public HomeController(ApplicationDbContext db, UserManager<IdentityUser> userManager,IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }


    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? categoryId, string? search)
    {
        var query = _db.Ads
            .Include(a => a.Category)
            .Where(a => a.Status == "Aprobat" && a.isActive);
    
        if (categoryId.HasValue)
        {
            query = query.Where(a => a.CategoryId == categoryId.Value);
        }
    
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(a => a.Title.Contains(search) || a.Description.Contains(search));
        }
    
        var approvedAds = await query
            .OrderByDescending(a => a.Id)
            .ToListAsync();
    
        ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        ViewBag.SelectedCategory = categoryId;
        ViewBag.Search = search;
    
        return View(approvedAds);
    }
}
