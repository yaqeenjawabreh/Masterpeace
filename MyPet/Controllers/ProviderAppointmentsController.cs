using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The provider's bookings (clinic, day care, trainer, walker): see them, mark a visit Completed, or cancel.
    //   /ProviderAppointments?status=Confirmed&q=sara
    //   POST /ProviderAppointments/Complete/1008
    //   POST /ProviderAppointments/Cancel/1008     (reason = sent to the customer)
    // A completed booking is what mypet pays the provider for (10 % commission), and the customer can rate it.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderAppointmentsController : ProviderBaseController
    {
        // the reasons a provider can give (the customer sees the chosen one on My bookings)
        private readonly string[] _cancelReasons = { "We are closed on this day", "We had an emergency", "The time is no longer available" };

        public ProviderAppointmentsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderAppointments?status=Confirmed&q=sara
        public async Task<IActionResult> Index(string? status, string? q)
        {
            var provider = await GetProviderAsync();
            if (provider == null || provider.ProviderType == "Shelter")
            {
                return NotFound();              // a shelter answers adoption requests instead
            }
            ViewBag.Provider = provider;

            // the 4 numbers at the top
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            DateOnly firstDay = new DateOnly(today.Year, today.Month, 1);
            ViewBag.TodayCount = await _context.Bookings.CountAsync(b => b.ProviderId == provider.ProviderId && b.BookingDate == today && b.Status != "Cancelled");
            ViewBag.UpcomingCount = await _context.Bookings.CountAsync(b => b.ProviderId == provider.ProviderId && b.BookingDate >= today && b.Status == "Confirmed");
            ViewBag.CompletedCount = await _context.Bookings.CountAsync(b => b.ProviderId == provider.ProviderId && b.BookingDate >= firstDay && b.Status == "Completed");
            ViewBag.CancelledCount = await _context.Bookings.CountAsync(b => b.ProviderId == provider.ProviderId && b.BookingDate >= firstDay && b.Status == "Cancelled");

            // the list: only THIS provider's bookings
            IQueryable<Booking> query = _context.Bookings
                .Include(b => b.Pet)
                .ThenInclude(p => p.Owner)
                .Where(b => b.ProviderId == provider.ProviderId);

            if (status == "Confirmed" || status == "Completed" || status == "Cancelled")
            {
                query = query.Where(b => b.Status == status);
            }

            // search: the pet's name, the customer's e-mail or name
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(b => b.Pet.Name.Contains(q)
                    || b.Pet.Owner!.Email!.Contains(q)
                    || _context.UserProfiles.Any(u => u.UserId == b.Pet.OwnerId && u.FullName.Contains(q)));
            }

            var bookings = await query
                .OrderByDescending(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .ToListAsync();

            // the customers' names are in UserProfiles
            var ownerIds = bookings.Select(b => b.Pet.OwnerId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();

            ViewBag.Status = status;
            ViewBag.Q = q;
            ViewBag.CancelReasons = _cancelReasons;
            return View(bookings);
        }

        // POST: /ProviderAppointments/Complete/1008   (the visit happened)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            // only a booking of THIS provider
            var booking = await _context.Bookings
                .Include(b => b.Pet)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.ProviderId == provider.ProviderId);
            if (booking == null)
            {
                return NotFound();
            }

            // only a Confirmed booking whose time has come
            DateTime startsAt = booking.BookingDate.ToDateTime(booking.StartTime);
            if (booking.Status != "Confirmed" || startsAt > DateTime.Now)
            {
                TempData["Error"] = "Only a confirmed booking whose time has come can be completed.";
                return RedirectToAction(nameof(Index));
            }

            booking.Status = "Completed";
            await _context.SaveChangesAsync();          // the trigger adds "Confirmed -> Completed" to BookingStatusLog

            TempData["Msg"] = booking.Pet.Name + "'s visit is completed. mypet pays you "
                            + booking.Payout.ToString("0.00") + " JD (" + booking.TotalPrice.ToString("0.00")
                            + " JD - 10% commission).";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ProviderAppointments/Cancel/1008   (the customer gets the money back on their card)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            var booking = await _context.Bookings
                .Include(b => b.Pet)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.ProviderId == provider.ProviderId);
            if (booking == null)
            {
                return NotFound();
            }

            // only a Confirmed booking that has not started; the reason must be one of the list
            DateTime startsAt = booking.BookingDate.ToDateTime(booking.StartTime);
            if (booking.Status != "Confirmed" || startsAt <= DateTime.Now)
            {
                TempData["Error"] = "Only a confirmed booking that has not started can be cancelled.";
                return RedirectToAction(nameof(Index));
            }
            if (reason == null || !_cancelReasons.Contains(reason))
            {
                TempData["Error"] = "Choose a reason for the customer.";
                return RedirectToAction(nameof(Index));
            }

            // who, why and when (the CHECK constraint CK_Bookings_Cancel needs CancelledBy and CancelledAt)
            booking.Status = "Cancelled";
            booking.CancelledBy = "Provider";
            booking.CancelReason = reason;
            booking.CancelledAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Msg"] = "The booking for " + booking.Pet.Name + " is cancelled. The customer gets "
                            + booking.TotalPrice.ToString("0.00") + " JD back on their card.";
            return RedirectToAction(nameof(Index));
        }

        // the signed-in provider (Providers.UserID = the login's id)
        private async Task<Provider?> GetProviderAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers.FirstOrDefaultAsync(p => p.UserId == userId);
        }
    }
}
