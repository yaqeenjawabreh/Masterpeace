using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // What mypet owes the provider. Customers pay mypet online; for every COMPLETED booking mypet keeps 10 %
    // and pays the provider the rest. The admin marks a payout "Paid" (Bookings.PayoutStatus) when the money is sent.
    // Shelters have no earnings: adoption is free.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderEarningsController : ProviderBaseController
    {
        public ProviderEarningsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderEarnings
        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User)!;
            var provider = await _context.Providers.FirstOrDefaultAsync(p => p.UserId == userId);
            if (provider == null || provider.ProviderType == "Shelter")
            {
                return NotFound();
            }
            ViewBag.Provider = provider;

            // every completed booking = one invoice
            var invoices = await _context.Bookings
                .Include(b => b.Pet)
                .Where(b => b.ProviderId == provider.ProviderId && b.Status == "Completed")
                .OrderByDescending(b => b.BookingDate)
                .ThenByDescending(b => b.StartTime)
                .ToListAsync();

            // the 4 numbers: this month, and what mypet still owes
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            decimal monthTotal = 0;
            decimal monthCommission = 0;
            decimal monthPayout = 0;
            decimal due = 0;
            foreach (var b in invoices)
            {
                if (b.BookingDate.Year == today.Year && b.BookingDate.Month == today.Month)
                {
                    monthTotal = monthTotal + b.TotalPrice;
                    monthCommission = monthCommission + b.Commission;
                    monthPayout = monthPayout + b.Payout;
                }
                if (b.PayoutStatus == "Due")
                {
                    due = due + b.Payout;
                }
            }
            ViewBag.MonthTotal = monthTotal;
            ViewBag.MonthCommission = monthCommission;
            ViewBag.MonthPayout = monthPayout;
            ViewBag.Due = due;

            // the customers' names are in UserProfiles
            var ownerIds = invoices.Select(b => b.Pet.OwnerId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();

            return View(invoices);
        }
    }
}
