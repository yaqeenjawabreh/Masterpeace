using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;

namespace MyPet.Controllers
{
    // "My orders": the shop orders of the signed-in customer
    [Authorize(Roles = "Owner")]
    public class MyOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MyOrdersController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /MyOrders
        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User)!;

            // only this customer's orders, newest first, with what is in each one
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var profile = await _context.UserProfiles.FindAsync(userId);
            ViewBag.FullName = profile?.FullName;

            return View(orders);
        }
    }
}
