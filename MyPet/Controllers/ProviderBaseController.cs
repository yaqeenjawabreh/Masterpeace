using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyPet.Data;

namespace MyPet.Controllers
{
    // The base class of every provider controller: ProviderDashboardController : ProviderBaseController.
    // It keeps the DbContext and the UserManager (protected: the child classes use them), and it checks
    // the account before EVERY action of those controllers:
    //   - still has the first password the admin gave (UserProfiles.MustChangePassword) -> Change password first
    //   - suspended by the admin -> Access denied
    [Authorize(Roles = "Provider")]
    public class ProviderBaseController : Controller
    {
        protected readonly ApplicationDbContext _context;
        protected readonly UserManager<IdentityUser> _userManager;

        public ProviderBaseController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 🆕 OnActionExecutionAsync: MVC calls it before the action runs. next() runs the action;
        // setting filterContext.Result instead stops it and sends that result (here: a redirect).
        public override async Task OnActionExecutionAsync(ActionExecutingContext filterContext, ActionExecutionDelegate next)
        {
            string? userId = _userManager.GetUserId(User);
            var profile = await _context.UserProfiles.FindAsync(userId);

            if (profile != null && profile.MustChangePassword)
            {
                filterContext.Result = RedirectToAction("ChangePassword", "Account");
                return;
            }
            if (profile != null && profile.Status == "Suspended")
            {
                filterContext.Result = RedirectToAction("AccessDenied", "Account");
                return;
            }

            await next();       // everything is fine: run the action
        }
    }
}
