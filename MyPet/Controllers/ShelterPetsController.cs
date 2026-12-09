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
    // "Our pets": the shelter's pets for adoption (CRUD), and each pet's vaccination record.
    // Only a shelter lists pets; each shelter sees and changes its own pets only.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ShelterPetsController : ProviderBaseController
    {
        // the allowed values (the same as the CHECK constraints of ShelterPets)
        private readonly string[] _types = { "Dog", "Cat" };
        private readonly string[] _genders = { "Male", "Female" };
        private readonly string[] _sizes = { "Small", "Medium", "Large" };
        private readonly string[] _goodWith = { "Yes", "With care", "No", "Not tested" };

        public ShelterPetsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ShelterPets
        public async Task<IActionResult> Index()
        {
            var shelter = await GetShelterAsync();
            if (shelter == null)
            {
                return NotFound();
            }
            ViewBag.Provider = shelter;

            var pets = await _context.ShelterPets
                .Include(p => p.AdoptionRequests)
                .Include(p => p.ShelterPetVaccinations)
                .Where(p => p.ShelterId == shelter.ProviderId)
                .OrderBy(p => p.Status)
                .ThenBy(p => p.Name)
                .ToListAsync();
            return View(pets);
        }

        // GET: /ShelterPets/Create
        public async Task<IActionResult> Create()
        {
            var shelter = await GetShelterAsync();
            if (shelter == null)
            {
                return NotFound();
            }
            ViewBag.Provider = shelter;
            LoadLists();
            return View(new ShelterPetViewModel());
        }

        // POST: /ShelterPets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ShelterPetViewModel model)
        {
            var shelter = await GetShelterAsync();
            if (shelter == null)
            {
                return NotFound();
            }

            await CheckModelAsync(model, 0);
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
                ViewBag.Provider = shelter;
                LoadLists();
                return View(model);
            }

            // ShelterId from the signed-in shelter; a new pet is Available
            var pet = new ShelterPet
            {
                ShelterId = shelter.ProviderId,
                Status = "Available",
                AddedAt = DateTime.Now
            };
            CopyToPet(model, pet);
            if (model.Photo != null)
            {
                pet.Image = await ImageHelper.ToImageAsync(model.Photo);     // a new row of Images, saved with the pet
            }
            _context.ShelterPets.Add(pet);
            await _context.SaveChangesAsync();

            TempData["Msg"] = pet.Name + " is on the adoption page now. Add the vaccination record below.";
            return RedirectToAction(nameof(Edit), new { id = pet.ShelterPetId });
        }

        // GET: /ShelterPets/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var shelter = await GetShelterAsync();
            var pet = await GetPetAsync(shelter, id);
            if (shelter == null || pet == null)
            {
                return NotFound();
            }

            var model = new ShelterPetViewModel
            {
                ShelterPetId = pet.ShelterPetId,
                Name = pet.Name,
                PetType = pet.PetType,
                Breed = pet.Breed,
                Gender = pet.Gender,
                AgeMonths = pet.AgeMonths,
                About = pet.About,
                Size = pet.Size,
                WeightKg = pet.WeightKg,
                Coat = pet.Coat,
                MicrochipNo = pet.MicrochipNo,
                NeuteredOn = pet.NeuteredOn?.ToDateTime(TimeOnly.MinValue),
                EnergyLevel = pet.EnergyLevel,
                GoodWithKids = pet.GoodWithKids,
                GoodWithDogs = pet.GoodWithDogs,
                GoodWithCats = pet.GoodWithCats,
                HealthNotes = pet.HealthNotes
            };
            await LoadEditPageAsync(shelter, pet);
            return View(model);
        }

        // POST: /ShelterPets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ShelterPetViewModel model)
        {
            var shelter = await GetShelterAsync();
            var pet = await GetPetAsync(shelter, id);
            if (shelter == null || pet == null)
            {
                return NotFound();
            }

            // the vaccines belong to the species: a pet with a vaccination record can't change from Dog to Cat
            if (model.PetType != pet.PetType && pet.ShelterPetVaccinations.Count > 0)
            {
                ModelState.AddModelError("PetType", "Remove the vaccination record first: its vaccines are for a " + pet.PetType.ToLower() + ".");
            }
            await CheckModelAsync(model, pet.ShelterPetId);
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
                await LoadEditPageAsync(shelter, pet);
                return View(model);
            }

            CopyToPet(model, pet);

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

            TempData["Msg"] = pet.Name + "'s profile is saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShelterPets/Delete/5   (only a pet nobody has asked for: requests are the families' history)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var shelter = await GetShelterAsync();
            var pet = await GetPetAsync(shelter, id);
            if (shelter == null || pet == null)
            {
                return NotFound();
            }
            if (await _context.AdoptionRequests.AnyAsync(r => r.ShelterPetId == pet.ShelterPetId))
            {
                TempData["Error"] = pet.Name + " has adoption requests, so it can't be deleted.";
                return RedirectToAction(nameof(Index));
            }

            // the vaccination rows first (their foreign key has no ON DELETE CASCADE), then the pet
            _context.ShelterPetVaccinations.RemoveRange(pet.ShelterPetVaccinations);
            _context.ShelterPets.Remove(pet);
            await _context.SaveChangesAsync();
            await ImageHelper.DeleteAsync(_context, pet.ImageId);      // its photo is not used any more

            TempData["Msg"] = pet.Name + " is deleted.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShelterPets/SaveVaccine/5   (adds the vaccine, or updates it if the pet already has it)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveVaccine(int id, int vaccineId, DateTime? givenOn, DateTime? nextDueOn, string? note)
        {
            var shelter = await GetShelterAsync();
            var pet = await GetPetAsync(shelter, id);
            if (shelter == null || pet == null)
            {
                return NotFound();
            }

            // the vaccine must be for this species (the CHECK constraint CK_ShelterPetVaccinations_Species)
            var vaccine = await _context.Vaccines.FindAsync(vaccineId);
            if (vaccine == null || vaccine.Species != pet.PetType)
            {
                TempData["Error"] = "Choose a vaccine for a " + pet.PetType.ToLower() + ".";
                return RedirectToAction(nameof(Edit), new { id });
            }
            if (givenOn == null && nextDueOn == null)
            {
                TempData["Error"] = "Enter when it was given, when it is due, or both.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            if (givenOn != null && givenOn.Value.Date > DateTime.Today)
            {
                TempData["Error"] = "The date it was given can't be in the future.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            if (givenOn != null && nextDueOn != null && nextDueOn <= givenOn)
            {
                TempData["Error"] = "The next due date must come after the date it was given.";     // CK_ShelterPetVaccinations_Dates
                return RedirectToAction(nameof(Edit), new { id });
            }

            // one row per pet per vaccine (the composite primary key): update it if it is there, otherwise add it
            var row = pet.ShelterPetVaccinations.FirstOrDefault(v => v.VaccineId == vaccineId);
            if (row == null)
            {
                row = new ShelterPetVaccination { ShelterPetId = pet.ShelterPetId, VaccineId = vaccineId };
                _context.ShelterPetVaccinations.Add(row);
            }
            row.GivenOn = givenOn == null ? null : DateOnly.FromDateTime(givenOn.Value);
            row.NextDueOn = nextDueOn == null ? null : DateOnly.FromDateTime(nextDueOn.Value);
            row.Note = string.IsNullOrWhiteSpace(note) ? null : (note.Length > 150 ? note.Substring(0, 150) : note.Trim());
            await _context.SaveChangesAsync();

            TempData["Msg"] = vaccine.Name + " is saved in " + pet.Name + "'s record.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        // POST: /ShelterPets/RemoveVaccine/5?vaccineId=3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveVaccine(int id, int vaccineId)
        {
            var shelter = await GetShelterAsync();
            var pet = await GetPetAsync(shelter, id);
            if (shelter == null || pet == null)
            {
                return NotFound();
            }
            var row = pet.ShelterPetVaccinations.FirstOrDefault(v => v.VaccineId == vaccineId);
            if (row != null)
            {
                _context.ShelterPetVaccinations.Remove(row);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Edit), new { id });
        }

        // ---------------------------------------------------------------------------------------------

        // the checks Data Annotations can't do: the values must be from the lists, the microchip must be unique
        private async Task CheckModelAsync(ShelterPetViewModel model, int petId)
        {
            if (!_types.Contains(model.PetType)) { ModelState.AddModelError("PetType", "Choose Dog or Cat."); }
            if (!_genders.Contains(model.Gender)) { ModelState.AddModelError("Gender", "Choose Male or Female."); }
            if (model.Size != null && !_sizes.Contains(model.Size)) { ModelState.AddModelError("Size", "Choose a size."); }
            if (!_goodWith.Contains(model.GoodWithKids)) { ModelState.AddModelError("GoodWithKids", "Choose one."); }
            if (!_goodWith.Contains(model.GoodWithDogs)) { ModelState.AddModelError("GoodWithDogs", "Choose one."); }
            if (!_goodWith.Contains(model.GoodWithCats)) { ModelState.AddModelError("GoodWithCats", "Choose one."); }
            if (model.NeuteredOn != null && model.NeuteredOn.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError("NeuteredOn", "The date can't be in the future.");
            }

            // a microchip number belongs to one pet only (the filtered UNIQUE index UX_ShelterPets_Microchip)
            if (!string.IsNullOrEmpty(model.MicrochipNo))
            {
                bool used = await _context.ShelterPets.AnyAsync(p => p.MicrochipNo == model.MicrochipNo && p.ShelterPetId != petId);
                if (used)
                {
                    ModelState.AddModelError("MicrochipNo", "Another pet already has this microchip number.");
                }
            }
        }

        // the form -> the table row (Status, ShelterId and AddedAt are never taken from the form)
        private void CopyToPet(ShelterPetViewModel model, ShelterPet pet)
        {
            pet.Name = model.Name.Trim();
            pet.PetType = model.PetType;
            pet.Breed = string.IsNullOrWhiteSpace(model.Breed) ? null : model.Breed.Trim();
            pet.Gender = model.Gender;
            pet.AgeMonths = model.AgeMonths!.Value;
            pet.About = string.IsNullOrWhiteSpace(model.About) ? null : model.About.Trim();
            pet.Size = string.IsNullOrEmpty(model.Size) ? null : model.Size;
            pet.WeightKg = model.WeightKg;
            pet.Coat = string.IsNullOrWhiteSpace(model.Coat) ? null : model.Coat.Trim();
            pet.MicrochipNo = string.IsNullOrEmpty(model.MicrochipNo) ? null : model.MicrochipNo;
            pet.NeuteredOn = model.NeuteredOn == null ? null : DateOnly.FromDateTime(model.NeuteredOn.Value);
            pet.EnergyLevel = model.EnergyLevel;
            pet.GoodWithKids = model.GoodWithKids;
            pet.GoodWithDogs = model.GoodWithDogs;
            pet.GoodWithCats = model.GoodWithCats;
            pet.HealthNotes = string.IsNullOrWhiteSpace(model.HealthNotes) ? null : model.HealthNotes.Trim();
        }

        // the lists of the dropdowns
        private void LoadLists()
        {
            ViewBag.Types = _types;
            ViewBag.Genders = _genders;
            ViewBag.Sizes = _sizes;
            ViewBag.GoodWith = _goodWith;
        }

        // the Edit page also shows the vaccination record and the vaccines of the species
        private async Task LoadEditPageAsync(Provider shelter, ShelterPet pet)
        {
            ViewBag.Provider = shelter;
            ViewBag.Pet = pet;
            ViewBag.ImageId = pet.ImageId;              // the current photo (shown next to the file box)
            ViewBag.Vaccines = await _context.Vaccines
                .Where(v => v.Species == pet.PetType)
                .OrderByDescending(v => v.IsCore)
                .ThenBy(v => v.Name)
                .ToListAsync();
            LoadLists();
        }

        // a pet of THIS shelter, with its vaccination record
        private async Task<ShelterPet?> GetPetAsync(Provider? shelter, int id)
        {
            if (shelter == null)
            {
                return null;
            }
            return await _context.ShelterPets
                .Include(p => p.ShelterPetVaccinations)
                .ThenInclude(v => v.Vaccine)
                .FirstOrDefaultAsync(p => p.ShelterPetId == id && p.ShelterId == shelter.ProviderId);
        }

        // the signed-in provider, if it is a shelter
        private async Task<Provider?> GetShelterAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers.FirstOrDefaultAsync(p => p.UserId == userId && p.ProviderType == "Shelter");
        }
    }
}
