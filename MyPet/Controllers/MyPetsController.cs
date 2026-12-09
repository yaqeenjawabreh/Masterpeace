using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Helpers;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // "My pets": the customer's own pets (CRUD). Every action works only on the signed-in user's pets.
    [Authorize(Roles = "Owner")]
    public class MyPetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        // the pet types the database accepts (CHECK constraint on Pets.PetType)
        private readonly List<string> _petTypes = new List<string> { "Dog", "Cat", "Bird", "Fish", "Other" };

        public MyPetsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /MyPets
        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User)!;

            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            await SetFullNameAsync(userId);
            return View(pets);
        }

        // GET: /MyPets/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.PetTypes = _petTypes;
            await SetFullNameAsync(_userManager.GetUserId(User)!);
            return View(new PetViewModel());
        }

        // POST: /MyPets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetViewModel model)
        {
            string userId = _userManager.GetUserId(User)!;

            if (!_petTypes.Contains(model.PetType))
            {
                ModelState.AddModelError("PetType", "Choose the type.");
            }
            CheckPhoto(model);
            if (!ModelState.IsValid)
            {
                ViewBag.PetTypes = _petTypes;
                await SetFullNameAsync(userId);
                return View(model);
            }

            var pet = new Pet
            {
                OwnerId = userId,                 // the owner is the signed-in user, never a form field
                Name = model.Name,
                PetType = model.PetType,
                AgeYears = model.AgeYears
            };
            if (model.Photo != null)
            {
                pet.Image = await ImageHelper.ToImageAsync(model.Photo);     // a new row of Images, saved with the pet
            }
            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            TempData["Msg"] = pet.Name + " was added to your pets.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /MyPets/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            string userId = _userManager.GetUserId(User)!;
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id && p.OwnerId == userId);
            if (pet == null)
            {
                return NotFound();   // not found, or someone else's pet
            }

            var model = new PetViewModel
            {
                PetId = pet.PetId,
                Name = pet.Name,
                PetType = pet.PetType,
                AgeYears = pet.AgeYears
            };

            ViewBag.PetTypes = _petTypes;
            ViewBag.ImageId = pet.ImageId;             // the current photo (shown next to the file box)
            await SetFullNameAsync(userId);
            return View(model);
        }

        // POST: /MyPets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetViewModel model)
        {
            if (id != model.PetId)
            {
                return NotFound();
            }

            string userId = _userManager.GetUserId(User)!;
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id && p.OwnerId == userId);
            if (pet == null)
            {
                return NotFound();
            }

            if (!_petTypes.Contains(model.PetType))
            {
                ModelState.AddModelError("PetType", "Choose the type.");
            }
            CheckPhoto(model);
            if (!ModelState.IsValid)
            {
                ViewBag.PetTypes = _petTypes;
                ViewBag.ImageId = pet.ImageId;
                await SetFullNameAsync(userId);
                return View(model);
            }

            pet.Name = model.Name;
            pet.PetType = model.PetType;
            pet.AgeYears = model.AgeYears;

            // the photo: a new file replaces the old one, "Remove the photo" takes it away
            int? oldImageId = pet.ImageId;
            if (model.Photo != null)
            {
                pet.Image = await ImageHelper.ToImageAsync(model.Photo);
            }
            else if (model.RemovePhoto)
            {
                pet.ImageId = null;
            }
            await _context.SaveChangesAsync();
            if (oldImageId != pet.ImageId)
            {
                await ImageHelper.DeleteAsync(_context, oldImageId);          // the old photo is not used any more
            }

            TempData["Msg"] = pet.Name + " was saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /MyPets/Delete/5   (the form on the Edit page, with confirm())
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string userId = _userManager.GetUserId(User)!;
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id && p.OwnerId == userId);
            if (pet == null)
            {
                return NotFound();
            }

            // a pet with bookings stays: its bookings and invoices point to it (FOREIGN KEY)
            bool hasBookings = await _context.Bookings.AnyAsync(b => b.PetId == id);
            if (hasBookings)
            {
                TempData["Error"] = pet.Name + " has bookings, so it can't be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();
            await ImageHelper.DeleteAsync(_context, pet.ImageId);      // its photo is not used any more

            TempData["Msg"] = pet.Name + " was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // the photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
        private void CheckPhoto(PetViewModel model)
        {
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }
        }

        // the customer's name for the side menu
        private async Task SetFullNameAsync(string userId)
        {
            var profile = await _context.UserProfiles.FindAsync(userId);
            ViewBag.FullName = profile?.FullName;
        }
    }
}
