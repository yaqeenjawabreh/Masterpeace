using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // My bookings: the customer's clinic, day care, training and walking bookings, and Cancel.
    // Bookings have no UserId column: a booking is the customer's when its pet is theirs (Pet.OwnerId).
    [Authorize(Roles = "Owner")]
    public class MyBookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MyBookingsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /MyBookings?tab=upcoming   (tab = upcoming, past or cancelled)
        public async Task<IActionResult> Index(string? tab)
        {
            string userId = _userManager.GetUserId(User)!;
            string fullName = (await _context.UserProfiles.FindAsync(userId))?.FullName ?? "";

            var bookings = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Include(b => b.Review)                 // to show "Rate" or the stars already given
                .Where(b => b.Pet.OwnerId == userId)
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .ToListAsync();

            // split them into the 3 tabs
            DateTime now = DateTime.Now;
            var upcoming = new List<Booking>();
            var past = new List<Booking>();
            var cancelled = new List<Booking>();
            foreach (var b in bookings)
            {
                DateTime startsAt = b.BookingDate.ToDateTime(b.StartTime);
                if (b.Status == "Cancelled")
                {
                    cancelled.Add(b);
                }
                else if (b.Status == "Confirmed" && startsAt > now)
                {
                    upcoming.Add(b);
                }
                else
                {
                    past.Add(b);               // Completed, or Confirmed but the time has passed
                }
            }
            past.Reverse();                    // the newest first
            cancelled.Reverse();

            ViewBag.FullName = fullName;
            ViewBag.UpcomingCount = upcoming.Count;
            ViewBag.PastCount = past.Count;
            ViewBag.CancelledCount = cancelled.Count;

            if (tab == "past")
            {
                ViewBag.Tab = "past";
                return View(past);
            }
            if (tab == "cancelled")
            {
                ViewBag.Tab = "cancelled";
                return View(cancelled);
            }
            ViewBag.Tab = "upcoming";
            return View(upcoming);
        }

        // POST: /MyBookings/Cancel/1013   (from the Cancel button, after confirm())
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            string userId = _userManager.GetUserId(User)!;

            // only the customer's own booking (the pet is theirs)
            var booking = await _context.Bookings
                .Include(b => b.Provider)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Pet.OwnerId == userId);
            if (booking == null)
            {
                return NotFound();
            }

            // only a Confirmed booking that has not started yet
            DateTime startsAt = booking.BookingDate.ToDateTime(booking.StartTime);
            if (booking.Status != "Confirmed" || startsAt <= DateTime.Now)
            {
                TempData["Error"] = "This booking can't be cancelled any more.";
                return RedirectToAction(nameof(Index));
            }

            // a cancelled booking always says who cancelled it and when (the CHECK constraint CK_Bookings_Cancel)
            booking.Status = "Cancelled";
            booking.CancelledBy = "Customer";
            booking.CancelledAt = DateTime.Now;
            await _context.SaveChangesAsync();          // the trigger adds "Confirmed -> Cancelled" to BookingStatusLog

            TempData["Msg"] = "Your booking at " + booking.Provider.BusinessName + " is cancelled. "
                            + booking.TotalPrice.ToString("0.##") + " JD goes back to your card ending " + booking.CardLast4 + ".";
            return RedirectToAction(nameof(Index), new { tab = "cancelled" });
        }
    }
}
