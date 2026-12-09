using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // Adoption: the shelter pets looking for a home, each pet's profile, and the adoption request.
    //   /Adoption?type=Cat&age=young&shelter=11    the list (anyone can see it)
    //   /Adoption/Details/5                          the pet's profile (anyone)
    //   POST /Adoption/SendRequest/5                 send a request (pet owners only)
    //   /Adoption/Confirmation/9                     the request that was just sent
    // Adoption is free: nothing is paid.
    public class AdoptionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AdoptionController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Adoption?type=Cat&age=young&shelter=11
        public async Task<IActionResult> Index(string? type, string? age, int? shelter)
        {
            // the pets still looking for a home (not Adopted), from shelters that are not suspended
            IQueryable<ShelterPet> query = _context.ShelterPets
                .Include(p => p.Shelter)
                .Include(p => p.ShelterPetVaccinations)
                .Where(p => p.Status != "Adopted")
                .Where(p => _context.UserProfiles.Any(u => u.UserId == p.Shelter.UserId && u.Status != "Suspended"));

            // the 3 filters
            if (type == "Cat" || type == "Dog")
            {
                query = query.Where(p => p.PetType == type);
            }
            if (age == "young")
            {
                query = query.Where(p => p.AgeMonths <= 12);       // up to 1 year
            }
            else if (age == "adult")
            {
                query = query.Where(p => p.AgeMonths > 12);
            }
            if (shelter != null)
            {
                query = query.Where(p => p.ShelterId == shelter);
            }

            ViewBag.Type = type;
            ViewBag.Age = age;
            ViewBag.Shelter = shelter;
            ViewBag.Shelters = await _context.Providers
                .Where(p => p.ProviderType == "Shelter")
                .OrderBy(p => p.BusinessName)
                .ToListAsync();

            // "Available" comes before "Pending" (A before P), then by name
            var pets = await query.OrderBy(p => p.Status).ThenBy(p => p.Name).ToListAsync();
            return View(pets);
        }

        // GET: /Adoption/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var pet = await _context.ShelterPets
                .Include(p => p.Shelter)
                .ThenInclude(s => s.Area)
                .ThenInclude(a => a.Governorate)
                .Include(p => p.ShelterPetVaccinations)
                .ThenInclude(v => v.Vaccine)
                .FirstOrDefaultAsync(p => p.ShelterPetId == id);
            if (pet == null)
            {
                return NotFound();
            }

            // the shelter's opening hours (the visit is during them)
            ViewBag.Week = await _context.ProviderHours
                .Where(h => h.ProviderId == pet.ShelterId)
                .ToListAsync();

            // the family's own request for this pet, if they sent one: the page shows it instead of the form
            AdoptionRequest? myRequest = null;
            if (User.IsInRole("Owner"))
            {
                string userId = _userManager.GetUserId(User)!;
                myRequest = await _context.AdoptionRequests
                    .FirstOrDefaultAsync(r => r.ShelterPetId == id && r.UserId == userId);
            }
            ViewBag.MyRequest = myRequest;

            return View(pet);
        }

        // POST: /Adoption/SendRequest/5   (the action is not called "Request": Controller already has a Request property)
        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendRequest(int id, string? message)
        {
            string userId = _userManager.GetUserId(User)!;

            var pet = await _context.ShelterPets.FindAsync(id);
            if (pet == null)
            {
                return NotFound();
            }
            if (pet.Status == "Adopted")
            {
                TempData["Error"] = pet.Name + " has already found a home.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // the message is required, at most 500 characters (Message is NVARCHAR(500))
            if (string.IsNullOrWhiteSpace(message) || message.Length > 500)
            {
                TempData["Error"] = "Tell the shelter a little about your home (up to 500 characters).";
                return RedirectToAction(nameof(Details), new { id });
            }

            // one request per family per pet: the table has UNIQUE (UserID, ShelterPetID)
            var old = await _context.AdoptionRequests
                .FirstOrDefaultAsync(r => r.ShelterPetId == id && r.UserId == userId);
            if (old != null && old.Status != "Withdrawn")
            {
                TempData["Error"] = "You already sent a request for " + pet.Name + ". You can follow it here.";
                return RedirectToAction("Index", "MyAdoptions");
            }

            AdoptionRequest request;
            if (old != null)
            {
                // they withdrew it before: the same row is opened again (only one row per family and pet)
                request = old;
                request.Message = message.Trim();
                request.RequestedAt = DateTime.Now;
                request.Status = "Pending";
                request.VisitAt = null;
                request.ClosedAt = null;
                request.CloseReason = null;
            }
            else
            {
                // UserId from the signed-in user, never from the form
                request = new AdoptionRequest
                {
                    UserId = userId,
                    ShelterPetId = id,
                    Message = message.Trim(),
                    RequestedAt = DateTime.Now,
                    Status = "Pending"
                };
                _context.AdoptionRequests.Add(request);
            }
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Confirmation), new { id = request.RequestId });
        }

        // GET: /Adoption/Confirmation/9   (only the family's own request)
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Confirmation(int id)
        {
            string userId = _userManager.GetUserId(User)!;
            var request = await _context.AdoptionRequests
                .Include(r => r.ShelterPet)
                .ThenInclude(p => p.Shelter)
                .FirstOrDefaultAsync(r => r.RequestId == id && r.UserId == userId);
            if (request == null)
            {
                return NotFound();
            }
            return View(request);
        }
    }
}
