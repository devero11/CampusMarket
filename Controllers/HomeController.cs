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
    public async Task<IActionResult> Index(int? categoryId, string? search, string? condition ,string? sortBy)
    {
        var query = _db.Ads
            .Include(a => a.Category)
            .Include(a => a.Reviews)
            .Where(a => a.Status == "Aprobat" && a.isActive);
    
        if (categoryId.HasValue)
        {
            query = query.Where(a => a.CategoryId == categoryId.Value);
        }
    
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(a => a.Title.Contains(search) || a.Description.Contains(search));
        }

        if(!string.IsNullOrWhiteSpace(condition))
        {
            query = query.Where(a => a.Condition == condition);
        }

        query = sortBy switch
        {
            "price_asc" => query
                             .OrderBy(a => a.Price)
                             .ThenByDescending(a=>a.Id),
            "price_desc" => query.OrderByDescending(a => a.Price)
                               .ThenByDescending(a => a.Id),
            "rating_asc" => query.OrderBy(a => a.Reviews.Where(r => r.Rating.HasValue)
                                                         .Average(r => (double?)r.Rating) ?? 0)
                    .ThenByDescending(a => a.Id),
            "rating_desc" => query.OrderByDescending(a => a.Reviews.Where(r => r.Rating.HasValue)
                                                                    .Average(r => (double?)r.Rating) ?? 0)
            .ThenByDescending(a=>a.Id),
            _ => query.OrderByDescending(a => a.Id) 
        };


        int _perPage = 3;
        int totalItems = await query.CountAsync();
        int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

        if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage ) || currentPage <  1)
        {
            currentPage = 1;
        }
        if(lastPage > 0 && currentPage > lastPage)
        {
            currentPage = lastPage;
        }
        var offset = (currentPage - 1) * _perPage;

        var approvedAds = await query
                            .Skip(offset)
                            .Take(_perPage)
                            .ToListAsync();

        var queryParams = new List<string>();
        if (categoryId.HasValue)
        {
            queryParams.Add($"categoryId={categoryId.Value}");
                
                }
        if(!string.IsNullOrWhiteSpace(search))
        {
            queryParams.Add($"search={Uri.EscapeDataString(search)}");
        }
        if(!string.IsNullOrWhiteSpace(condition))
        {
            queryParams.Add($"condition={Uri.EscapeDataString(condition)}");
        }
        if(!string.IsNullOrWhiteSpace(sortBy))
        {
            queryParams.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        }

        ViewBag.PaginationBaseUrl = queryParams.Any()
                 ? "/Home/Index?" + string.Join("&", queryParams) + "&page"
                 : "/Home/Index?page";

        ViewBag.lastPage = lastPage;
        ViewBag.CurrentPage = currentPage;

        ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

        ViewBag.Conditions = new List<string> { "Nou", "Ca nou", "Folosit" };
        ViewBag.SelectedCategory = categoryId;
        ViewBag.Search = search;

        ViewBag.SelectedCondition = condition;
        ViewBag.SortBy = sortBy;
        return View(approvedAds);
    }
}
