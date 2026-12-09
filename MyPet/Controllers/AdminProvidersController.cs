using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The admin adds providers (clinics, day care, trainers, walkers, shelters), edits their basics, and suspends them.
    // Adding one = the same 3 steps as dbo.sp_AddProvider: the login (Identity), the role, the UserProfile + Provider rows.
    // The new account is "Invited" with MustChangePassword: on the first sign-in they choose their own password.
    [Authorize(Roles = "Admin")]
    public class AdminProvidersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        // the types (CK_Providers_Type) and the names shown for them
        private readonly string[] _types = { "Clinic", "DayCare", "Trainer", "Walker", "Shelter" };
        private readonly string[] _typeNames = { "Clinics", "Day care", "Trainers", "Walkers", "Shelters" };

        public AdminProvidersController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /AdminProviders?type=Clinic&status=Invited&q=gold
        public async Task<IActionResult> Index(string? type, string? status, string? q)
        {
            IQueryable<Provider> query = _context.Providers
                .Include(p => p.User)
                .Include(p => p.Area)
                .ThenInclude(a => a.Governorate);

            if (type != null && _types.Contains(type))
            {
                query = query.Where(p => p.ProviderType == type);
            }
            if (status == "Active" || status == "Invited" || status == "Suspended")
            {
                query = query.Where(p => _context.UserProfiles.Any(u => u.UserId == p.UserId && u.Status == status));
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(p => p.BusinessName.Contains(q) || p.User!.Email!.Contains(q));
            }

            var providers = await query.OrderBy(p => p.ProviderType).ThenBy(p => p.BusinessName).ToListAsync();

            // the accounts' status and join date are in UserProfiles
            var ids = providers.Select(p => p.UserId).ToList();
            ViewBag.Profiles = await _context.UserProfiles.Where(u => ids.Contains(u.UserId)).ToListAsync();

            ViewBag.Type = type;
            ViewBag.Status = status;
            ViewBag.Q = q;
            ViewBag.Types = _types;
            ViewBag.TypeNames = _typeNames;
            return View(providers);
        }

        // GET: /AdminProviders/Create?type=Clinic
        public async Task<IActionResult> Create(string? type)
        {
            await LoadListsAsync();
            var model = new AdminProviderViewModel();
            if (type != null && _types.Contains(type))
            {
                model.ProviderType = type;
            }
            return View(model);
        }

        // POST: /AdminProviders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProviderViewModel model)
        {
            if (!_types.Contains(model.ProviderType))
            {
                ModelState.AddModelError("ProviderType", "Choose the type.");
            }
            var area = await _context.Areas.FindAsync(model.AreaId ?? 0);
            if (area == null)
            {
                ModelState.AddModelError("AreaId", "Choose the area.");
            }
            if (model.Email != null && await _userManager.FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError("Email", "This email already has an account.");
            }
            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return View(model);
            }

            // 1) the login (Identity hashes the password)
            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.Phone
            };
            var result = await _userManager.CreateAsync(user, model.Password!);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                await LoadListsAsync();
                return View(model);
            }

            // 2) the role
            await _userManager.AddToRoleAsync(user, "Provider");

            // 3) the profile ("Invited" until the first sign-in) and the provider row
            _context.UserProfiles.Add(new UserProfile
            {
                UserId = user.Id,
                FullName = model.BusinessName.Trim(),
                Status = "Invited",
                MustChangePassword = true,
                GovernorateId = area!.GovernorateId,
                CreatedAt = DateTime.Now
            });
            _context.Providers.Add(new Provider
            {
                UserId = user.Id,
                ProviderType = model.ProviderType,
                BusinessName = model.BusinessName.Trim(),
                AreaId = area.AreaId,
                Phone = model.Phone,
                SlotMinutes = 30,              // the same defaults as the table
                MinNoticeHours = 0
            });
            await _context.SaveChangesAsync();

            TempData["Msg"] = model.BusinessName + " is added. They sign in with " + model.Email
                            + " and the first password, then choose their own and set their price and hours.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminProviders/Edit/3   (the basics only)
        public async Task<IActionResult> Edit(int id)
        {
            var provider = await _context.Providers.Include(p => p.User).FirstOrDefaultAsync(p => p.ProviderId == id);
            if (provider == null)
            {
                return NotFound();
            }

            var model = new AdminProviderViewModel
            {
                ProviderType = provider.ProviderType,
                BusinessName = provider.BusinessName,
                AreaId = provider.AreaId,
                Phone = provider.Phone,
                Email = provider.User?.Email
            };
            ViewBag.ProviderId = provider.ProviderId;
            await LoadListsAsync();
            return View(model);
        }

        // POST: /AdminProviders/Edit/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminProviderViewModel model)
        {
            var provider = await _context.Providers.Include(p => p.User).FirstOrDefaultAsync(p => p.ProviderId == id);
            if (provider == null)
            {
                return NotFound();
            }

            // the login email, the password and the type are not changed here
            ModelState.Remove("Email");
            ModelState.Remove("Password");
            ModelState.Remove("ProviderType");

            var area = await _context.Areas.FindAsync(model.AreaId ?? 0);
            if (area == null)
            {
                ModelState.AddModelError("AreaId", "Choose the area.");
            }
            if (!ModelState.IsValid)
            {
                model.ProviderType = provider.ProviderType;
                model.Email = provider.User?.Email;
                ViewBag.ProviderId = provider.ProviderId;
                await LoadListsAsync();
                return View(model);
            }

            provider.BusinessName = model.BusinessName.Trim();
            provider.AreaId = area!.AreaId;
            provider.Phone = model.Phone;

            // the profile shows the same name and governorate
            var profile = await _context.UserProfiles.FindAsync(provider.UserId);
            if (profile != null)
            {
                profile.FullName = provider.BusinessName;
                profile.GovernorateId = area.GovernorateId;
            }
            await _context.SaveChangesAsync();

            TempData["Msg"] = provider.BusinessName + " is saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /AdminProviders/ToggleStatus/3   (Suspend, or Activate again)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var provider = await _context.Providers.FindAsync(id);
            if (provider == null)
            {
                return NotFound();
            }
            var profile = await _context.UserProfiles.FindAsync(provider.UserId);
            if (profile == null)
            {
                return NotFound();
            }

            if (profile.Status == "Suspended")
            {
                // back to Active, or to Invited if they never signed in
                profile.Status = profile.MustChangePassword ? "Invited" : "Active";
                TempData["Msg"] = provider.BusinessName + " is " + profile.Status.ToLower() + " again.";
            }
            else
            {
                // a suspended provider can't log in, and pet owners can't find or book them
                profile.Status = "Suspended";
                TempData["Msg"] = provider.BusinessName + " is suspended. Their confirmed bookings stay: cancel them on Bookings if needed.";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // the lists of the form: the types, and the governorates with their areas (for the <optgroup>s)
        private async Task LoadListsAsync()
        {
            ViewBag.Types = _types;
            ViewBag.TypeNames = _typeNames;
            ViewBag.Governorates = await _context.Governorates
                .Include(g => g.Areas)
                .OrderBy(g => g.Name)
                .ToListAsync();
        }
    }
}
