using CampusMarket.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{

    [Authorize]
    public class OrdersController : Controller
    {

        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public OrdersController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var orders = await _db.Orders
                            .Include(o => o.OrderItems)
                            .Where(o => o.UserId == userId)
                            .OrderByDescending(o => o.OrderDate)
                            .ToListAsync();
            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {

            var userId = _userManager.GetUserId(User);
            var order = await _db.Orders
                            .Include(o => o.OrderItems)
                                .ThenInclude(o => o.Ad)
                            .Where(o => o.Id == id)
                            .FirstOrDefaultAsync();

            if (order == null) return NotFound();

            if(order.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }


            return View(order);
        }


        [HttpGet]
        [Authorize(Roles = "Seller")]
        public async Task<IActionResult> Sales()
        {
            var sellId = _userManager.GetUserId(User);

            var sales = await _db.OrderItems
                          .Include(oi => oi.Order)
                                .ThenInclude(o => o!.User)
                            .Include(oi => oi.Ad)
                            .Where(oi => oi.SellerId == sellId)
                            .OrderByDescending(oi => oi.Order!.OrderDate)
                            .ToListAsync();

            var buyId = sales
                   .Where(s => s.Order != null)
                   .Select(s => s.Order!.UserId)
                   .Distinct()
                    .ToList();

            var buyProf = await _db.UserProfiles
                    .Where(p => buyId.Contains(p.UserId))
                    .ToDictionaryAsync(p => p.UserId) ;

            ViewBag.BuyerProfiles = buyProf;

            return View(sales);

        }
 
    }
}
