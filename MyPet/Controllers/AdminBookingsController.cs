using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // All the bookings of every provider. The admin can cancel a Confirmed booking for a provider who can't
    // (the same rules as dbo.sp_AdminCancelBooking): CancelledBy = 'Admin', a reason, and the customer is refunded.
    [Authorize(Roles = "Admin")]
    public class AdminBookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        // the reasons the admin can give (the customer and the provider see the chosen one)
        private readonly string[] _cancelReasons =
        {
            "The provider is unavailable and could not cancel it",
            "The provider is closed or has an emergency",
            "The customer asked mypet support to cancel",
            "Duplicate or mistaken booking",
            "Safety or policy concern"
        };

        public AdminBookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminBookings?status=Confirmed&type=Walker&q=rocky
        public async Task<IActionResult> Index(string? status, string? type, string? q)
        {
            IQueryable<Booking> query = _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider);

            if (status == "Confirmed" || status == "Completed" || status == "Cancelled")
            {
                query = query.Where(b => b.Status == status);
            }
            if (type == "Clinic" || type == "DayCare" || type == "Trainer" || type == "Walker")
            {
                query = query.Where(b => b.Provider.ProviderType == type);
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(b => b.BookingId.ToString() == q || b.Pet.Name.Contains(q) || b.Provider.BusinessName.Contains(q)
                    || _context.UserProfiles.Any(u => u.UserId == b.Pet.OwnerId && u.FullName.Contains(q)));
            }

            var bookings = await query.OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.StartTime).ToListAsync();
            var ownerIds = bookings.Select(b => b.Pet.OwnerId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();
            ViewBag.Status = status;
            ViewBag.Type = type;
            ViewBag.Q = q;
            return View(bookings);
        }

        // GET: /AdminBookings/Details/1008
        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Pet)
                .ThenInclude(p => p.Owner)
                .Include(b => b.Provider)
                .Include(b => b.BookingStatusLogs)          // the history the trigger trg_Bookings_LogStatus wrote
                .Include(b => b.Review)
                .FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null)
            {
                return NotFound();
            }
            ViewBag.Customer = await _context.UserProfiles.FindAsync(booking.Pet.OwnerId);
            ViewBag.CancelReasons = _cancelReasons;
            return View(booking);
        }

        // POST: /AdminBookings/Cancel/1008
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            // a completed booking was already delivered; a cancelled one is already refunded
            if (booking.Status != "Confirmed")
            {
                TempData["Error"] = "Booking #" + id + " is " + booking.Status + ": only a confirmed booking can be cancelled.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (reason == null || !_cancelReasons.Contains(reason))
            {
                TempData["Error"] = "Choose a reason: the customer and the provider see it.";
                return RedirectToAction(nameof(Details), new { id });
            }

            booking.Status = "Cancelled";
            booking.CancelledBy = "Admin";
            booking.CancelReason = reason;
            booking.CancelledAt = DateTime.Now;
            await _context.SaveChangesAsync();              // the trigger adds "Confirmed -> Cancelled" to the history

            TempData["Msg"] = "Booking #" + id + " is cancelled. " + booking.TotalPrice.ToString("0.00")
                            + " JD goes back to the card ending " + booking.CardLast4 + ".";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
