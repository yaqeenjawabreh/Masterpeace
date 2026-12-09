using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // "My account": the customer's personal information and their latest activity
    [Authorize(Roles = "Owner")]
    public class MyAccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MyAccountController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /MyAccount
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }
            var profile = await _context.UserProfiles.FindAsync(user.Id);

            // fill the form with what is saved now
            var model = new ProfileViewModel
            {
                FullName = profile?.FullName ?? "",
                Phone = user.PhoneNumber ?? "",
                GovernorateId = profile?.GovernorateId
            };

            await FillViewBagAsync(user.Id, profile?.FullName);
            return View(model);
        }

        // POST: /MyAccount   ("Save changes")
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await FillViewBagAsync(user.Id, model.FullName);
                return View(model);
            }

            // the name and the city are in UserProfiles
            var profile = await _context.UserProfiles.FindAsync(user.Id);
            if (profile == null)
            {
                return NotFound();
            }
            profile.FullName = model.FullName;
            profile.GovernorateId = model.GovernorateId;
            await _context.SaveChangesAsync();

            // the phone is in the login (AspNetUsers): Identity saves it
            user.PhoneNumber = model.Phone;
            await _userManager.UpdateAsync(user);

            TempData["Msg"] = "Your information is saved.";
            return RedirectToAction(nameof(Index));
        }

        // the cities for the drop-down, the name for the side menu, and the latest activity
        private async Task FillViewBagAsync(string userId, string? fullName)
        {
            ViewBag.FullName = fullName;
            ViewBag.Governorates = await _context.Governorates
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem { Value = g.GovernorateId.ToString(), Text = g.Name })
                .ToListAsync();

            // the last 3 bookings of the customer's pets, and the last 3 orders
            ViewBag.Bookings = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Where(b => b.Pet.OwnerId == userId)
                .OrderByDescending(b => b.BookingDate)
                .Take(3)
                .ToListAsync();

            ViewBag.Orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Take(3)
                .ToListAsync();
        }
    }
}
