using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Helpers;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The provider's profile: the price and the description pet owners see on the list.
    // The basics (name, area, phone, e-mail) are shown, but only the admin changes them.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderProfileController : ProviderBaseController
    {
        public ProviderProfileController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderProfile
        public async Task<IActionResult> Index()
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }
            ViewBag.Provider = provider;
            ViewBag.ImageId = provider.ImageId;          // the current photo

            // fill the form from the table
            var model = new ProviderProfileViewModel
            {
                Price = provider.Price,
                About = provider.About,
                Specialty = provider.Specialty,
                YearsExperience = provider.YearsExperience
            };
            return View(model);
        }

        // POST: /ProviderProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProviderProfileViewModel model)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            // every type except a shelter needs a price: without one, pet owners can't book it
            if (provider.ProviderType != "Shelter" && model.Price == null)
            {
                ModelState.AddModelError("Price", "Enter your price: without one, pet owners can't book you.");
            }

            // the photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Provider = provider;
                ViewBag.ImageId = provider.ImageId;
                return View(model);
            }

            // copy only these fields to the table (the ViewModel has nothing else)
            if (provider.ProviderType != "Shelter")
            {
                provider.Price = model.Price;
            }
            provider.About = string.IsNullOrWhiteSpace(model.About) ? null : model.About.Trim();
            if (provider.ProviderType == "Trainer")
            {
                provider.Specialty = string.IsNullOrWhiteSpace(model.Specialty) ? null : model.Specialty.Trim();
                provider.YearsExperience = model.YearsExperience;
            }
            // the photo: a new file replaces the old one, "Remove the photo" takes it away
            int? oldImageId = provider.ImageId;
            if (model.Photo != null)
            {
                provider.Image = await ImageHelper.ToImageAsync(model.Photo);
            }
            else if (model.RemovePhoto)
            {
                provider.ImageId = null;
            }
            await _context.SaveChangesAsync();
            if (oldImageId != provider.ImageId)
            {
                await ImageHelper.DeleteAsync(_context, oldImageId);          // the old photo is not used any more
            }

            TempData["Msg"] = "Your profile is saved. Pet owners see the changes straight away.";
            return RedirectToAction(nameof(Index));
        }

        // the signed-in provider, with the area and the governorate (shown on the page)
        private async Task<Provider?> GetProviderAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers
                .Include(p => p.Area)
                .ThenInclude(a => a.Governorate)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }
    }
}
