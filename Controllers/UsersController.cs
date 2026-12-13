
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Components.RenderTree;


namespace CampusMarket.Controllers
{

    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;


        public UsersController (ApplicationDbContext db, UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _db = db;
            _userManager = userManager;
            _roleManager = roleManager;
        }



        public async Task<IActionResult> Index ()
        {
            ViewBag.UsersList = await _db.Users
                                        .OrderBy(u => u.UserName)
                                        .ToListAsync();
            ViewBag.Profiles = await _db.UserProfiles
                                         .ToDictionaryAsync(p => p.UserId);
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
                    
            }

            return View();


        }

        public async Task<IActionResult> Show(string id)
        {
            IdentityUser? user = await _db.Users.FindAsync(id);

            if (user is null) return NotFound();

            ViewBag.Roles = await _userManager.GetRolesAsync(user);
            ViewBag.UserCurent = _userManager.GetUserId(User);
            ViewBag.Profile = await _db.UserProfiles
                                .FirstOrDefaultAsync(u => u.UserId == id);

            return View(user);

        }


        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            IdentityUser? user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            var profile = await _db.UserProfiles
                             .Where(u => u.UserId == id)
                             .FirstOrDefaultAsync();
            ViewBag.FullName = profile?.FullName;
            ViewBag.AllRoles = await GetAllRoles();

            var roleNames = await _userManager.GetRolesAsync(user);

            ViewBag.UserRole = await _roleManager
                                .Roles
                                .Where(r => r.Name != null && roleNames.Contains(r.Name))
                                .Select(r => r.Id)
                                .FirstOrDefaultAsync();
            return View(user);                     
        }


        [HttpPost]
        public async Task<IActionResult> Edit(string id,IdentityUser newData , [FromForm] string? newRole, [FromForm] string? fullName)
        {

            IdentityUser? user = await _db.Users.FindAsync(id);

            if (user is null) return NotFound();

            IdentityRole? role = string.IsNullOrEmpty(newRole) ? null : await _roleManager.FindByIdAsync(newRole);

            if(role?.Name is null)
            {
                ModelState.AddModelError("newRole", "Selectati un rol");
            }

            if(user.Id == _userManager.GetUserId(User) && role?.Name != "Admin")
            {
                ModelState.AddModelError("newRole", "Nu iti revoca propriul rol de Admin");
            }

            if(!ModelState.IsValid)
            {

                newData.Id = id;
                ViewBag.AllRoles = await GetAllRoles();
                ViewBag.UserRole = newRole;
                return View(newData);
            }

            user.UserName = newData.UserName;
            user.Email = newData.Email;
            user.PhoneNumber = newData.PhoneNumber;

            IdentityResult result = await _userManager.UpdateAsync(user);
            if(!result.Succeeded)
            {
                foreach(var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                newData.Id = id;
                ViewBag.FullName = fullName;
                ViewBag.AllRoles = await GetAllRoles();
                ViewBag.UserRole = newRole;
                return View(newData);
            }

            var profile = await _db.UserProfiles
                            .FirstOrDefaultAsync(u => u.UserId == id);

            if (profile != null)
            {
                profile.FullName = fullName?.Trim() ?? profile.FullName;
                profile.ContactPhone = newData.PhoneNumber;
                await _db.SaveChangesAsync();
            }
            else
            {
                if(!string.IsNullOrWhiteSpace(fullName))
                {
                    _db.UserProfiles.Add(new UserProfile
                    {
                        UserId = id,
                        FullName = fullName.Trim(),
                        ContactPhone = newData.PhoneNumber
                    });
                    await _db.SaveChangesAsync();
                }
            }
            var currentRoles = await _userManager.GetRolesAsync(user);
            bool wasSell = currentRoles.Contains("Seller");
            bool isStillSell = role?.Name == "Seller";
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if(role?.Name != null)
            {
                await _userManager.AddToRoleAsync(user, role.Name);
            }
            if(wasSell && !isStillSell)
            {
                var oldReq = await _db.SellerRequests
                            .Where(s => s.UserId == id)
                            .ToListAsync();

                _db.SellerRequests.RemoveRange(oldReq);
                

                var sellAds = await _db.Ads
                                .Where(a => a.SellerId == id)
                                .ToListAsync();
                foreach(var ad in sellAds)
                {
                    ad.isActive = false;
                    ad.Status = "Respins";
                    ad.AdminFeedback = "Drepturile de vanzator au fost revocate. ";

                }

                await _db.SaveChangesAsync();

            }


            TempData["message"] = "Utilizatorul a fost modificat.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index"); 

        }


        public async Task<IActionResult> Delete(string id)
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null) return NotFound();
            if(user.Id == _userManager.GetUserId(User) )
            {
                TempData["message"] = "Nu va puteti sterge propriul cont";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            var cartItems = await _db.CartItems
                                .Where(c => c.UserId == id)
                                .ToListAsync();

            var fav = await _db.FavoriteItems
                                .Where(c => c.UserId == id)
                                .ToListAsync();

            var revs = await _db.Reviews
                                .Where(c => c.UserId == id)
                                .ToListAsync();
            var sellerReq = await _db.SellerRequests
                                .Where(c => c.UserId == id)
                                .ToListAsync();
            var orders = await _db.Orders
                                .Where(c => c.UserId == id)
                                .ToListAsync();

            var ads = await _db.Ads
                                .Where(c => c.SellerId == id)
                                .ToListAsync();

            _db.CartItems.RemoveRange(cartItems);
            _db.FavoriteItems.RemoveRange(fav);
            _db.Reviews.RemoveRange(revs);
            _db.SellerRequests .RemoveRange(sellerReq);
            _db.Orders.RemoveRange(orders);
            _db.Ads.RemoveRange(ads);

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();


            TempData["message"] = "Utilizatorul a fost sters.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");

        }





        [NonAction]
        public async Task<IEnumerable<SelectListItem>> GetAllRoles()
        {
            var selectList = new List<SelectListItem>();
            var roles = await _roleManager.Roles
                            .OrderBy(r => r.Name)
                            .ToListAsync();
            foreach(var role in roles)
            {
                selectList.Add(new SelectListItem
                {
                    Value = role.Id,
                    Text = role.Name
                });
            }
            return selectList;
        }

    }
}
