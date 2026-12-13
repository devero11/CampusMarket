using Microsoft.AspNetCore.Mvc;
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.AccessControl;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class CartItemsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public CartItemsController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userid = _userManager.GetUserId(User);
            var items = await _db.CartItems
                            .Include(c => c.Ad)
                                .ThenInclude(c => c.Category)
                            .Where(c => c.UserId == userid)
                            .ToListAsync();
            return View(items);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int adId, int quantity = 1)
        {
            if (quantity < 1)
            {
                quantity = 1;
            }
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads
                        .Where(a => a.Id == adId)
                        .FirstOrDefaultAsync();

            if (ad == null || !ad.isActive || ad.Status != "Aprobat")
            {
                TempData["error"] = "Produsul nu mai este disponibil.";
                return RedirectToAction("Index", "Home"); 
            }


            if(ad.SellerId == userId)
            {
                TempData["error"] = "Nu iti poti rezerva propriile produse.";
                return RedirectToAction("Details", "Ads", new { id = adId });
            }

            if(ad.Stock <= 0)
            {
                TempData["error"] = "Produsul nu mai este disponibil.";
                return RedirectToAction("Details", "Ads", new { id = adId });


             }

            var exisItem = await _db.CartItems
                            .Where(c => c.UserId == userId && c.AdId == adId)
                            .FirstOrDefaultAsync();
            var newQuant = (exisItem?.Quantity ?? 0) + quantity;
            if(newQuant > ad.Stock)
            {
                TempData["error"] = $"Stoc insuficient. Disponibil: {ad.Stock} buc.";
                return RedirectToAction("Details", "Ads", new { id = adId });

          
            }
            if(exisItem != null)
            {
                exisItem.Quantity = newQuant;
            }
            else
            {
                _db.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    AdId = adId,
                    Quantity = quantity
                });
            }
            await _db.SaveChangesAsync();
            TempData["message"] = "Produsul a fost adaugat in cos.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int id, int quantity)
        {
            var userId = _userManager.GetUserId(User);
            var item = await _db.CartItems
                           .Include(c => c.Ad)
                           .Where(c => c.UserId == userId && c.Id == id )
                           .FirstOrDefaultAsync();

            if (item == null) return NotFound();


            if(quantity <=0)
            {
                _db.CartItems.Remove(item);
                await _db.SaveChangesAsync();
                return RedirectToAction("Index");

            }

            if(item.Ad == null || item.Ad.Stock <= 0 || !item.Ad.isActive || item.Ad.Status != "Aprobat")
            {
                TempData["error"] = "Produsul nu mai este disponibil.";
                return RedirectToAction("Index");

            }

            if(quantity > item.Ad.Stock)
            {
                TempData["error"] = $"Stoc insuficient pentru \"{item.Ad.Title}\". Disponibil: {item.Ad.Stock} buc.";
                return RedirectToAction("Index");
            }

            item.Quantity = quantity;
            await _db.SaveChangesAsync();
            return RedirectToAction("Index"); 
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async  Task<IActionResult> Remove(int id) {
            var userId = _userManager.GetUserId(User);
            var item = await _db.CartItems
                                .Where(c => c.Id == id && c.UserId == userId)
                                .FirstOrDefaultAsync();
            if(item != null)
            {
                _db.CartItems.Remove(item);
                await _db.SaveChangesAsync();
                TempData["message"] = "Produsul a fost eliminat din cos.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var userId = _userManager.GetUserId(User);
            var items = await _db.CartItems
                            .Include(c => c.Ad)
                            .Where(c=> c.UserId == userId)
                            .ToListAsync();

            if(!items.Any())
            {
                TempData["message"] = "Cosul tau este gol.";
                return RedirectToAction("Index");

            }

            foreach(var item in items)
            {
                if(item.Ad == null || !item.Ad.isActive || item.Ad.Status != "Aprobat" || item.Ad.Stock <= 0)
                {
                    TempData["error"] = $"Produsul '{item.Ad?.Title ?? "necunoscut"}' nu mai este disponibil.";
                    return RedirectToAction("Index");
                }
                if(item.Ad.SellerId == userId)
                {
                    TempData["error"] = "Nu iti poti rezerva propriile produse.";
                    return RedirectToAction("Index");

                }
                if(item.Quantity > item.Ad.Stock)
                {
                    TempData["error"] = $"Stoc insuficient pentru '{item.Ad.Title}'. Disponibil: {item.Ad.Stock} buc.";
                    return RedirectToAction("Index");
                }
            }

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.Now,
                Status = "Rezervata",
                TotalPrice = items.Sum(i => i.Ad!.Price * i.Quantity)


            };



            foreach(var item in items)
            {
                order.OrderItems.Add(new OrderItem
                {
                    AdId = item.AdId,
                    SellerId = item.Ad!.SellerId,
                    AdTitle = item.Ad.Title,
                    Quantity = item.Quantity,
                    UnitPrice = item.Ad.Price
                });


                item.Ad.Stock -= item.Quantity;
            }
            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(items);
            await _db.SaveChangesAsync();

            TempData["message"] = "Rezervarea a fost efectuta cu succes! Informatii despre plata si preluare vor fi trimis pe email! ";
            return RedirectToAction("Details", "Orders", new {id = order.Id});

        }
    }
}
