using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The provider's home page after logging in: today's work and this month's numbers.
    // Clinics, day care, trainers and walkers see their bookings; a shelter sees its pets and adoption requests.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderDashboardController : ProviderBaseController
    {
        public ProviderDashboardController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderDashboard
        public async Task<IActionResult> Index()
        {
            // the signed-in provider (Providers.UserID = the login's id)
            string userId = _userManager.GetUserId(User)!;
            var provider = await _context.Providers
                .Include(p => p.ProviderHours)
                .FirstOrDefaultAsync(p => p.UserId == userId);
            if (provider == null)
            {
                return NotFound();
            }
            ViewBag.Provider = provider;              // the layout shows the name, the icon and the menu

            // the next day off
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            ViewBag.NextDayOff = await _context.ProviderDaysOffs
                .Where(d => d.ProviderId == provider.ProviderId && d.OffDate >= today)
                .OrderBy(d => d.OffDate)
                .FirstOrDefaultAsync();

            if (provider.ProviderType == "Shelter")
            {
                // a shelter: its pets and the adoption requests waiting for an answer
                ViewBag.PetsAvailable = await _context.ShelterPets.CountAsync(p => p.ShelterId == provider.ProviderId && p.Status == "Available");
                ViewBag.VisitsBooked = await _context.AdoptionRequests.CountAsync(r => r.ShelterPet.ShelterId == provider.ProviderId && r.Status == "Approved");
                ViewBag.AdoptedCount = await _context.ShelterPets.CountAsync(p => p.ShelterId == provider.ProviderId && p.Status == "Adopted");

                var requests = await _context.AdoptionRequests
                    .Include(r => r.ShelterPet)
                    .Where(r => r.ShelterPet.ShelterId == provider.ProviderId && r.Status == "Pending")
                    .OrderBy(r => r.RequestedAt)
                    .ToListAsync();
                ViewBag.Requests = requests;

                // the families' names are in UserProfiles
                var familyIds = requests.Select(r => r.UserId).ToList();
                ViewBag.Customers = await _context.UserProfiles.Where(u => familyIds.Contains(u.UserId)).ToListAsync();

                return View("Shelter");
            }

            // the bookings of this month (and today's, which are in this month too)
            DateOnly firstDay = new DateOnly(today.Year, today.Month, 1);
            DateOnly nextMonth = firstDay.AddMonths(1);
            var monthBookings = await _context.Bookings
                .Include(b => b.Pet)
                .ThenInclude(p => p.Owner)
                .Where(b => b.ProviderId == provider.ProviderId && b.BookingDate >= firstDay && b.BookingDate < nextMonth)
                .OrderBy(b => b.StartTime)
                .ToListAsync();

            // the numbers of the 4 cards
            var todayList = new List<Booking>();
            int monthCount = 0;
            decimal invoiced = 0;
            decimal payout = 0;
            foreach (var b in monthBookings)
            {
                if (b.Status == "Cancelled")
                {
                    continue;
                }
                monthCount++;
                if (b.BookingDate == today)
                {
                    todayList.Add(b);
                }
                if (b.Status == "Completed")
                {
                    invoiced = invoiced + b.TotalPrice;
                    payout = payout + b.Payout;
                }
            }
            ViewBag.Today = todayList;
            ViewBag.MonthCount = monthCount;
            ViewBag.Invoiced = invoiced;
            ViewBag.Payout = payout;

            // the next visit (for the badge on the photo)
            ViewBag.Next = await _context.Bookings
                .Include(b => b.Pet)
                .Where(b => b.ProviderId == provider.ProviderId && b.Status == "Confirmed"
                    && (b.BookingDate > today || (b.BookingDate == today && b.StartTime > TimeOnly.FromDateTime(DateTime.Now))))
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .FirstOrDefaultAsync();

            // the last 3 completed bookings ("Recent invoices")
            var recent = await _context.Bookings
                .Include(b => b.Pet)
                .ThenInclude(p => p.Owner)
                .Where(b => b.ProviderId == provider.ProviderId && b.Status == "Completed")
                .OrderByDescending(b => b.BookingDate)
                .Take(3)
                .ToListAsync();
            ViewBag.Recent = recent;

            // the customers' names are in UserProfiles (the customer = the pet's owner)
            var ownerIds = todayList.Select(b => b.Pet.OwnerId).ToList();
            ownerIds.AddRange(recent.Select(b => b.Pet.OwnerId));
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();

            return View();
        }
    }
}
