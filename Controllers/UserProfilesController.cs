using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{

    [Authorize]
    public class UserProfilesController : Controller
    {

        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public UserProfilesController(ApplicationDbContext db, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var prof = await _db.UserProfiles
                            .Include(p => p.User)
                            .Where(p => p.UserId == userId)
                            .FirstOrDefaultAsync();
            if (prof == null) return RedirectToAction("Edit");
            return View(prof);

        }

        [AllowAnonymous]
        public async Task<IActionResult> Details (string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var user= await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            var profile = await _db.UserProfiles
                            .Include(p => p.User)
                            .Where(p => p.UserId == id)
                            .FirstOrDefaultAsync();

            ViewBag.UserEmail = user.Email;
            return View(profile);
        }


        public async Task<IActionResult> Edit()
        {
            var userId = _userManager.GetUserId(User);

            var profile = await _db.UserProfiles
                            .Include(p => p.User)
                            .Where(p => p.UserId == userId)
                            .FirstOrDefaultAsync();

            return View(profile ?? new UserProfile());
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UserProfile form, IFormFile? img)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Challenge();

            var exisProf = await _db.UserProfiles
                            .Where(p => p.UserId == userId)
                            .FirstOrDefaultAsync();

            var allExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            string? newFileName = null;
            string? newFilePath = null; 

            if(img!= null && img.Length > 0)
            {
                var ext = Path.GetExtension(img.FileName).ToLowerInvariant();
                if(!allExt.Contains(ext))
                {
                    ModelState.AddModelError("Image", "Format invalid , sunt permise doar : .jpg, .jpeg, .png, .webp");
                }
            }
            if (!ModelState.IsValid)
            {
                form.Image = exisProf?.Image;
                return View(form);
            }


            if(img != null && img.Length > 0)
            {
                var imgFolder = Path.Combine(_env.WebRootPath, "images", "avatars");
                Directory.CreateDirectory(imgFolder);
                newFileName = Guid.NewGuid().ToString() + Path.GetExtension(img.FileName).ToLowerInvariant();
                newFilePath = Path.Combine(imgFolder, newFileName);

                using(var stream = new FileStream(newFilePath, FileMode.Create))
                {
                    await img.CopyToAsync(stream);
                }
            }
            var oldImg = exisProf?.Image;



            try
            {
                if (exisProf == null)
                {
                    exisProf = new UserProfile
                    {
                        UserId = userId
                    };
                    _db.UserProfiles.Add(exisProf);
                }
                exisProf.FullName = form.FullName;
                exisProf.Faculty = form.Faculty;

                exisProf.ContactPhone = form.ContactPhone;
                exisProf.Bio = form.Bio;


                if (newFileName != null)
                {
                    exisProf.Image = "/images/avatars/" + newFileName;
                }

                await _db.SaveChangesAsync();

                if (newFileName != null && !string.IsNullOrEmpty(oldImg))
                {
                    var oldFilePath = Path.Combine(
                        _env.WebRootPath,
                        oldImg.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                TempData["message"] = "Profilul a fost actualizat.";
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                if (!string.IsNullOrEmpty(newFilePath) && System.IO.File.Exists(newFilePath))
                {
                    System.IO.File.Delete(newFilePath);
                }

                ModelState.AddModelError("", "A aparut o eroare la actualizarea profilului. Te rugam sa incerci din nou!");
                form.Image = oldImg;
                return View(form);
            }

        }

    }
}
