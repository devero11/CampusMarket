using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class AdsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;
        public AdsController(ApplicationDbContext db, UserManager<IdentityUser> userManager,IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _env = env;
        }

        [HttpGet]
        [Authorize(Roles = "Seller")]
        public async Task<IActionResult> New()
        {
            Ad ad = new Ad();
            ad.Categ = await GetAllCategories();
            return View(ad);
        }

        [HttpPost]
        [Authorize(Roles = "Seller")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> New(Ad ad, IFormFile? image)
        {
            ModelState.Remove("SellerId");
            ModelState.Remove("ImageUrl");

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if(image == null || image.Length == 0)
            {
                ModelState.AddModelError("ImageUrl", "Imaginea este obligatorie.");

            }
            else
            {
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext))
                {
                    ModelState.AddModelError("ImageUrl", "Format inalid. Sunt permise doar : .jpeg, .jpg, .png, .webp");
                }
            }
            if(!ModelState.IsValid)
            {
                ad.Categ = await GetAllCategories();
                return View(ad);
            }

            var imagesFolder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(imagesFolder);
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image!.FileName).ToLowerInvariant();
            var filePath = Path.Combine(imagesFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream); 
            }

            try
            {
                ad.ImageUrl = "/images/" + fileName;
                ad.SellerId = _userManager.GetUserId(User)!;
                ad.Status = "In asteptare";
                ad.isActive = false ;

                _db.Ads.Add(ad);
                await _db.SaveChangesAsync();
                TempData["message"] = "Anuntul a fost adaugat si este in asteptarea aprobarii administratorului";
                return RedirectToAction("MyAds");
            }
            catch(Exception)
            {
                ModelState.AddModelError("", "A aparut o eroare la salvarea anuntului. Te rugam sa incerci din nou!");
                ad.Categ = await GetAllCategories();
                return View(ad);
            }
        }


        [HttpGet]
        [Authorize(Roles ="Seller")]
        public async Task<IActionResult> MyAds()
        {
            var userId = _userManager.GetUserId(User);
            var ads = await _db.Ads
                .Include(a => a.Category)
                .Where(a => a.SellerId == userId)
                .OrderByDescending(a => a.Id)
                .ToListAsync();
            return View(ads);
        }

        [NonAction]
        public async Task<IEnumerable<SelectListItem>> GetAllCategories()
        {
            var selectList = new List<SelectListItem>();
            var categories = await _db.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            foreach(var category in categories)
            {
                selectList.Add(new SelectListItem
                {
                    Value = category.Id.ToString(),
                    Text = category.Name
                });
                

            }
            return selectList;
        }


//////////////////////////////////////////        
// Edit and Delete 
//////////////////////////////////////////

      [HttpGet]
      [Authorize(Roles = "Seller")]
      public async Task<IActionResult> Edit(int id)
      {
          var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id);
          if (ad == null)
          {
              return NotFound();
          }

          var userId = _userManager.GetUserId(User);
          if (ad.SellerId != userId)
          {
              return Forbid();
          }

          ad.Categ = await GetAllCategories();
          return View(ad);
      }


//////////////////////////////////////////

      [HttpPost]
      [Authorize(Roles = "Seller")]
      [ValidateAntiForgeryToken]
      public async Task<IActionResult> Edit(int id, Ad ad, IFormFile? image)
      {
          if (id != ad.Id)
          {
              return BadRequest();
          }

          ModelState.Remove("SellerId");
          ModelState.Remove("ImageUrl");

          var existingAd = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id);
          if (existingAd == null)
          {
              return NotFound();
          }

          var userId = _userManager.GetUserId(User);
          if (existingAd.SellerId != userId)
          {
              return Forbid();
          }

          var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
          string? newFileName = null;
          string? newFilePath = null;

          if (image != null && image.Length > 0)
          {
              var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
              if (!allowedExt.Contains(ext))
              {
                  ModelState.AddModelError("ImageUrl", "Format invalid. Sunt permise doar : .jpeg, .jpg, .png, .webp");
              }
          }

          if (!ModelState.IsValid)
          {
              ad.ImageUrl = existingAd.ImageUrl;
              ad.Categ = await GetAllCategories();
              return View(ad);
          }

          if (image != null && image.Length > 0)
          {
              var imagesFolder = Path.Combine(_env.WebRootPath, "images");
              Directory.CreateDirectory(imagesFolder);
              newFileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName).ToLowerInvariant();
              newFilePath = Path.Combine(imagesFolder, newFileName);

              using (var stream = new FileStream(newFilePath, FileMode.Create))
              {
                  await image.CopyToAsync(stream);
              }
          }

          var oldImageUrl = existingAd.ImageUrl;

          try
          {
              existingAd.Title = ad.Title;
              existingAd.Description = ad.Description;
              existingAd.Price = ad.Price;
              existingAd.CategoryId = ad.CategoryId;
              existingAd.Status = "In asteptare";
              existingAd.AdminFeedback = null;
              existingAd.isActive = false;
                existingAd.Condition = ad.Condition;
                existingAd.Stock = ad.Stock;

              if (newFileName != null)
              {
                  existingAd.ImageUrl = "/images/" + newFileName;
              }


              await _db.SaveChangesAsync();

              if (newFileName != null && !string.IsNullOrEmpty(oldImageUrl))
              {
                  var oldFilePath = Path.Combine(
                      _env.WebRootPath,
                      oldImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                  if (System.IO.File.Exists(oldFilePath))
                  {
                      System.IO.File.Delete(oldFilePath);
                  }
              }

              TempData["message"] = "Anuntul a fost actualizat.";
              return RedirectToAction("MyAds");
          }
          catch (Exception)
          {
              if (!string.IsNullOrEmpty(newFilePath) && System.IO.File.Exists(newFilePath))
              {
                  System.IO.File.Delete(newFilePath);
              }

              ModelState.AddModelError("", "A aparut o eroare la actualizarea anuntului. Te rugam sa incerci din nou!");
              ad.ImageUrl = existingAd.ImageUrl;
              ad.Categ = await GetAllCategories();
              return View(ad);
          }
      }




//////////////////////////////////////////
//////////////////////////////////////////
//////////////////////////////////////////

      [HttpPost]
      [Authorize(Roles = "Seller")]
      [ValidateAntiForgeryToken]
      public async Task<IActionResult> Delete(int id)
      {
          var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id);
          if (ad == null)
          {
              return NotFound();
          }

          var userId = _userManager.GetUserId(User);
          if (ad.SellerId != userId)
          {
              return Forbid();
          }

          var imageUrl = ad.ImageUrl;

          try
          {
              _db.Ads.Remove(ad);
              await _db.SaveChangesAsync();

              if (!string.IsNullOrEmpty(imageUrl))
              {
                  var filePath = Path.Combine(
                      _env.WebRootPath,
                      imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                  if (System.IO.File.Exists(filePath))
                  {
                      System.IO.File.Delete(filePath);
                  }
              }

              TempData["message"] = "Anuntul a fost sters.";
              return RedirectToAction("MyAds");
          }
          catch (Exception)
          {
              TempData["message"] = "A aparut o eroare la stergerea anuntului. Te rugam sa incerci din nou!";
              return RedirectToAction("MyAds");
          }
      }



//////////////////////////////////////////
/// Admin logic 
//////////////////////////////////////////

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageAds()
        {
            var allAds = await _db.Ads
                .Include(a => a.Category)
                .OrderByDescending(a => a.Id)
                .ToListAsync();


            var sellers = await _userManager.GetUsersInRoleAsync("Seller");
            var activeSellIds = new List<string>();

            foreach(var seller in sellers)
            {
                activeSellIds.Add(seller.Id);
            }
            ViewBag.ActiveSellerIds = activeSellIds; 

             

            return View(allAds);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminFeedback)
        {
            var allowedStatuses = new[] { "In asteptare", "Aprobat", "Respins" };
            if (!allowedStatuses.Contains(status))
            {
                return BadRequest();
            }
        
            var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null)
            {
                return NotFound();
            }


            var seller = await _userManager.FindByIdAsync(ad.SellerId);
            bool isSeller = seller!= null &&
                await _userManager.IsInRoleAsync(seller, "Seller");

            if(!isSeller)
            {
                TempData["error"] = $"Nu poti modifica statusul anuntului \"{ad.Title}\" deoarece utilizatorul nu mai are rol de Seller" ;
                return RedirectToAction("ManageAds");
            }
        
            if (status == "Respins" && string.IsNullOrWhiteSpace(adminFeedback))
            {
                TempData["error"] = $"Trebuie sa introduci un motiv/feedback pentru a respinge anuntul \"{ad.Title}\" .";
                return RedirectToAction("ManageAds");
            }
        
            ad.Status = status;
            ad.isActive = (status == "Aprobat");
            ad.AdminFeedback = (status == "Respins") ? adminFeedback!.Trim() : null;
        
            await _db.SaveChangesAsync();
        
            TempData["message"] = $"Statusul anuntului \"{ad.Title}\" a fost actualizat la: {status}.";
            return RedirectToAction("ManageAds");
        }



        [HttpGet]
        public async Task<IActionResult>Details(int id)
        {
            var ad = await _db.Ads
                        .Include(a => a.Category)
                        .Include(a => a.Seller)
                        .Include(a => a.Reviews)
                            .ThenInclude(r => r.User)
                        .FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null) return NotFound();
            var currentuser = _userManager.GetUserId(User);
            if ((!ad.isActive || ad.Status != "Aprobat") &&
                ad.SellerId != currentuser && !User.IsInRole("Admin"))
                return NotFound();

            var profile = await _db.UserProfiles
                                .FirstOrDefaultAsync(p => p.UserId == ad.SellerId);
            ViewBag.SellerName = !string.IsNullOrWhiteSpace(profile?.FullName) ? profile.FullName
                : (ad.Seller?.UserName ?? "Necunoscut");
            ViewBag.CurrentUserId = currentuser;


            return View(ad);

        }


        [HttpPost]
        [Authorize(Roles = "Seller")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var ad = await _db.Ads
                        .Where(a => a.Id == id)
                        .FirstOrDefaultAsync();
            if (ad == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (userId != ad.SellerId)
            {
                return Forbid();
            }

            if(ad.Status == "Aprobat" || ad.Status == "In asteptare")
            {
                ad.Status = "Inactiv";
                ad.isActive = false;
                await _db.SaveChangesAsync();
                TempData["message"] = $"Anuntul cu \"{ad.Title}\" a fost dezactivat. ";
            }

            return RedirectToAction("MyAds");
         }



        [HttpPost]
        [Authorize(Roles="Seller")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestApproval(int id)
        {
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads
                            .Where(a => a.Id == id)
                            .FirstOrDefaultAsync();
            if (ad == null) return NotFound();

            if (ad.SellerId != userId) return Forbid();

            if (ad.Status == "Inactiv" || ad.Status == "Respins")
            {
                ad.Status = "In asteptare";
                ad.isActive = false;
                ad.AdminFeedback = null;
                await _db.SaveChangesAsync();

                TempData["message"] = $"Anuntul \"{ad.Title}\" a fost trimis din nou spre aprobare. ";
            }

            return RedirectToAction("MyAds");
        }
    }
}
