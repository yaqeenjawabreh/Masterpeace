using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // Feedback = a row in Reviews:
    //   /Feedback            general feedback about the Shop or the Website (ProviderID and BookingID stay NULL)
    //   /Feedback/Rate/1003  the "Rate" button of a completed booking: the stars count toward the provider's rating
    //   /Feedback/Thanks/12  the thank-you page
    // The trigger trg_Reviews_UpdateRating works out the provider's AvgRating and ReviewCount by itself.
    [Authorize(Roles = "Owner")]
    public class FeedbackController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public FeedbackController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Feedback
        public async Task<IActionResult> Index()
        {
            await LoadSidebarAsync();
            await LoadBookingsToRateAsync();
            return View(new FeedbackViewModel());
        }

        // POST: /Feedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(FeedbackViewModel model)
        {
            if (model.Topic != "Shop" && model.Topic != "Website")
            {
                ModelState.AddModelError("Topic", "Choose a topic.");
            }
            if (!ModelState.IsValid)
            {
                await LoadSidebarAsync();
                await LoadBookingsToRateAsync();
                return View(model);
            }

            var review = new Review
            {
                UserId = _userManager.GetUserId(User)!,     // never from the form
                ServiceType = model.Topic!,                 // Shop / Website: no provider, no booking
                Rating = (byte)model.Rating!.Value,
                Message = model.Message!.Trim(),
                Status = "Pending",                         // the admin publishes or hides it
                CreatedAt = DateTime.Now
            };
            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Thanks), new { id = review.ReviewId });
        }

        // GET: /Feedback/Rate/1003   (id = the booking)
        public async Task<IActionResult> Rate(int id)
        {
            var booking = await GetBookingToRateAsync(id);
            if (booking == null)
            {
                return RedirectToAction("Index", "MyBookings");     // the message is in TempData
            }

            ViewBag.Booking = booking;
            await LoadSidebarAsync();
            return View(new FeedbackViewModel());
        }

        // POST: /Feedback/Rate/1003
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(int id, FeedbackViewModel model)
        {
            var booking = await GetBookingToRateAsync(id);
            if (booking == null)
            {
                return RedirectToAction("Index", "MyBookings");
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Booking = booking;
                await LoadSidebarAsync();
                return View(model);
            }

            // Reviews.ServiceType uses the service's name: Trainer -> Training, Walker -> Walking
            string serviceType = booking.Provider.ProviderType;        // Clinic, DayCare
            if (serviceType == "Trainer")
            {
                serviceType = "Training";
            }
            else if (serviceType == "Walker")
            {
                serviceType = "Walking";
            }

            var review = new Review
            {
                UserId = _userManager.GetUserId(User)!,
                ProviderId = booking.ProviderId,
                BookingId = booking.BookingId,                 // one review per booking (a UNIQUE index)
                ServiceType = serviceType,
                Rating = (byte)model.Rating!.Value,
                Message = model.Message!.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.Now
            };
            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();              // the trigger updates the provider's AvgRating

            return RedirectToAction(nameof(Thanks), new { id = review.ReviewId });
        }

        // GET: /Feedback/Thanks/12   (only the customer's own review)
        public async Task<IActionResult> Thanks(int id)
        {
            string userId = _userManager.GetUserId(User)!;
            var review = await _context.Reviews
                .Include(r => r.Provider)
                .FirstOrDefaultAsync(r => r.ReviewId == id && r.UserId == userId);
            if (review == null)
            {
                return NotFound();
            }
            return View(review);
        }

        // ---------------------------------------------------------------------------------------------

        // The booking can be rated: it is the customer's (their pet), Completed, and not rated yet.
        // Otherwise null, with the reason in TempData["Error"].
        private async Task<Booking?> GetBookingToRateAsync(int id)
        {
            string userId = _userManager.GetUserId(User)!;
            var booking = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Include(b => b.Review)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Pet.OwnerId == userId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found.";
                return null;
            }
            if (booking.Status != "Completed")
            {
                TempData["Error"] = "You can rate a booking after the visit is completed.";
                return null;
            }
            if (booking.Review != null)
            {
                TempData["Error"] = "You already rated this booking. Thank you!";
                return null;
            }
            return booking;
        }

        // the completed bookings not rated yet: the Index page lists them with a "Rate" button
        private async Task LoadBookingsToRateAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            ViewBag.ToRate = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Where(b => b.Pet.OwnerId == userId && b.Status == "Completed" && b.Review == null)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        // the account sidebar shows the customer's name
        private async Task LoadSidebarAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            ViewBag.FullName = (await _context.UserProfiles.FindAsync(userId))?.FullName ?? "";
        }
    }
}
