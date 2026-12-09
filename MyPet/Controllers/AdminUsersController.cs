using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // Every account: pet owners, providers and admins (UserProfiles + Identity's AspNetUsers and roles).
    // The admin can suspend or activate a pet owner here (providers are suspended on the Providers page).
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminUsersController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /AdminUsers?role=Owner&status=Suspended&q=sara
        public async Task<IActionResult> Index(string? role, string? status, string? q)
        {
            IQueryable<UserProfile> query = _context.UserProfiles
                .Include(u => u.User)
                .Include(u => u.Governorate);

            if (status == "Active" || status == "Invited" || status == "Suspended")
            {
                query = query.Where(u => u.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(u => u.FullName.Contains(q) || u.User!.Email!.Contains(q) || u.User!.PhoneNumber!.Contains(q));
            }
            var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();

            // the role of each account (Identity's roles), and the list filtered by role
            var roles = await GetRolesAsync();
            if (role == "Owner" || role == "Provider" || role == "Admin")
            {
                users = users.Where(u => roles.ContainsKey(u.UserId) && roles[u.UserId] == role).ToList();
            }

            // how many bookings each pet owner made (a booking belongs to the owner of its pet)
            ViewBag.BookingOwners = await _context.Bookings.Select(b => b.Pet.OwnerId).ToListAsync();
            ViewBag.Roles = roles;
            ViewBag.Role = role;
            ViewBag.Status = status;
            ViewBag.Q = q;
            return View(users);
        }

        // GET: /AdminUsers/Details/00000000-0000-0000-0000-000000000002   (the id is the login's id: text)
        public async Task<IActionResult> Details(string id)
        {
            var profile = await _context.UserProfiles
                .Include(u => u.User)
                .Include(u => u.Governorate)
                .FirstOrDefaultAsync(u => u.UserId == id);
            if (profile == null)
            {
                return NotFound();
            }

            var roles = await GetRolesAsync();
            ViewBag.Role = roles.ContainsKey(id) ? roles[id] : "-";
            ViewBag.Pets = await _context.Pets.Where(p => p.OwnerId == id).OrderBy(p => p.Name).ToListAsync();
            ViewBag.Bookings = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Where(b => b.Pet.OwnerId == id)
                .OrderByDescending(b => b.BookingDate)
                .Take(10)
                .ToListAsync();
            ViewBag.Orders = await _context.Orders.Where(o => o.UserId == id).OrderByDescending(o => o.OrderDate).ToListAsync();
            ViewBag.Adoptions = await _context.AdoptionRequests.Include(r => r.ShelterPet).Where(r => r.UserId == id).ToListAsync();
            ViewBag.Provider = await _context.Providers.FirstOrDefaultAsync(p => p.UserId == id);
            return View(profile);
        }

        // POST: /AdminUsers/ToggleStatus/00000000-...   (pet owners only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var profile = await _context.UserProfiles.FindAsync(id);
            if (profile == null)
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null || !await _userManager.IsInRoleAsync(user, "Owner"))
            {
                TempData["Error"] = "Providers are suspended on the Providers page, and admins can't be suspended here.";
                return RedirectToAction(nameof(Details), new { id });
            }

            profile.Status = profile.Status == "Suspended" ? "Active" : "Suspended";
            await _context.SaveChangesAsync();

            TempData["Msg"] = profile.FullName + (profile.Status == "Suspended" ? " is suspended: they can't log in." : " is active again.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // each login's role: { user id -> "Owner" / "Provider" / "Admin" } (each mypet account has one role)
        private async Task<Dictionary<string, string>> GetRolesAsync()
        {
            var roles = new Dictionary<string, string>();
            foreach (var roleName in new[] { "Owner", "Provider", "Admin" })
            {
                foreach (var u in await _userManager.GetUsersInRoleAsync(roleName))
                {
                    roles[u.Id] = roleName;
                }
            }
            return roles;
        }
    }
}
