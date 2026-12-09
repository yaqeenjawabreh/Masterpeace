using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // Log in, Sign up, Log out, Change password, Access denied. Uses Identity's UserManager and SignInManager.
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public AccountController(ApplicationDbContext context, UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: /Account/Login   (returnUrl = the page the user wanted before logging in)
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "Wrong email or password.");
                return View(model);
            }

            // a suspended account can't log in (Status is in UserProfiles)
            var profile = await _context.UserProfiles.FindAsync(user.Id);
            if (profile != null && profile.Status == "Suspended")
            {
                ModelState.AddModelError("", "This account is suspended. Please contact mypet support.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, false);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Wrong email or password.");
                return View(model);
            }

            // the first sign-in of a provider the admin added: choose a new password first
            if (profile != null && profile.MustChangePassword)
            {
                return RedirectToAction(nameof(ChangePassword));
            }

            // back to the page they wanted (only a page of OUR site: Url.IsLocalUrl), otherwise the home page
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // the admin and the providers go to their dashboards, everyone else to the home page
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Index", "AdminDashboard");
            }
            if (await _userManager.IsInRoleAsync(user, "Provider"))
            {
                return RedirectToAction("Index", "ProviderDashboard");
            }
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register   (a new pet owner)
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // the Terms box must be ticked (an unticked checkbox sends nothing, so AgreeTerms stays false)
            if (!model.AgreeTerms)
            {
                ModelState.AddModelError("AgreeTerms", "You must agree to continue.");
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1) the login (Identity hashes the password and writes AspNetUsers)
            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.Phone
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                // e.g. "Email 'sara@example.com' is already taken."
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(model);
            }

            // 2) the role: every new sign-up is a pet owner (never taken from the form)
            await _userManager.AddToRoleAsync(user, "Owner");

            // 3) the profile: what mypet keeps besides the login
            var profile = new UserProfile
            {
                UserId = user.Id,
                FullName = model.FullName,
                Status = "Active",
                MustChangePassword = false,
                CreatedAt = DateTime.Now
            };
            _context.UserProfiles.Add(profile);
            await _context.SaveChangesAsync();

            // 4) log them in straight away
            await _signInManager.SignInAsync(user, false);

            TempData["Msg"] = "Welcome to mypet, " + model.FullName + "!";
            return RedirectToAction("Index", "Home");
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/ChangePassword   (from My account, or forced on a provider's first sign-in)
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            ViewBag.FirstTime = await IsFirstSignInAsync();
            return View();
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            ViewBag.FirstTime = await IsFirstSignInAsync();
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(model);
            }

            // the account is no longer "Invited": the provider chose their own password
            var profile = await _context.UserProfiles.FindAsync(user.Id);
            if (profile != null)
            {
                profile.MustChangePassword = false;
                if (profile.Status == "Invited")
                {
                    profile.Status = "Active";
                }
                await _context.SaveChangesAsync();
            }

            await _signInManager.RefreshSignInAsync(user);   // stay logged in with the new password

            TempData["Msg"] = "Your new password is saved.";
            if (await _userManager.IsInRoleAsync(user, "Provider"))
            {
                return RedirectToAction("Index", "ProviderDashboard");
            }
            return RedirectToAction("Index", "Home");
        }

        // true when the signed-in user must still replace the password the admin gave them
        private async Task<bool> IsFirstSignInAsync()
        {
            string? userId = _userManager.GetUserId(User);
            var profile = await _context.UserProfiles.FindAsync(userId);
            return profile != null && profile.MustChangePassword;
        }

        // GET: /Account/AccessDenied   (logged in, but the role can't open that page)
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
