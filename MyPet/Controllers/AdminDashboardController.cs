using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The admin's home page: this month's numbers, what is waiting, and the latest bookings and orders.
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminDashboard
        public async Task<IActionResult> Index()
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            DateOnly firstDay = new DateOnly(today.Year, today.Month, 1);
            DateTime firstDayTime = firstDay.ToDateTime(TimeOnly.MinValue);

            // the bookings and the orders of this month (not cancelled)
            var monthBookings = await _context.Bookings
                .Include(b => b.Provider)
                .Where(b => b.BookingDate >= firstDay && b.Status != "Cancelled")
                .ToListAsync();
            var monthOrders = await _context.Orders
                .Where(o => o.OrderDate >= firstDayTime && o.Status != "Cancelled")
                .ToListAsync();

            // the money of this month, and the bookings of each service
            decimal revenue = 0;
            decimal commission = 0;
            int clinic = 0, dayCare = 0, training = 0, walking = 0;
            foreach (var b in monthBookings)
            {
                revenue = revenue + b.TotalPrice;
                if (b.Status == "Completed")
                {
                    commission = commission + b.Commission;
                }
                if (b.Provider.ProviderType == "Clinic") { clinic++; }
                if (b.Provider.ProviderType == "DayCare") { dayCare++; }
                if (b.Provider.ProviderType == "Trainer") { training++; }
                if (b.Provider.ProviderType == "Walker") { walking++; }
            }
            foreach (var o in monthOrders)
            {
                revenue = revenue + (o.Total ?? 0);
            }

            // what mypet still owes the providers (completed bookings not paid out yet)
            var due = await _context.Bookings
                .Where(b => b.Status == "Completed" && b.PayoutStatus == "Due")
                .ToListAsync();
            decimal payoutsDue = 0;
            foreach (var b in due)
            {
                payoutsDue = payoutsDue + b.Payout;
            }

            ViewBag.Users = await _context.UserProfiles.CountAsync();
            ViewBag.Providers = await _context.Providers.CountAsync();
            ViewBag.MonthBookings = monthBookings.Count;
            ViewBag.MonthOrders = monthOrders.Count;
            ViewBag.Revenue = revenue;
            ViewBag.Commission = commission;
            ViewBag.PayoutsDue = payoutsDue;
            ViewBag.ByService = new int[] { clinic, dayCare, training, walking };

            // waiting for the admin
            ViewBag.InvitedProviders = await _context.UserProfiles.CountAsync(u => u.Status == "Invited");
            ViewBag.PendingReviews = await _context.Reviews.CountAsync(r => r.Status == "Pending");
            ViewBag.OrdersToShip = await _context.Orders.CountAsync(o => o.Status == "Processing");

            // the latest 5 bookings and orders
            var recentBookings = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .OrderByDescending(b => b.CreatedAt)
                .Take(5)
                .ToListAsync();
            ViewBag.RecentBookings = recentBookings;
            ViewBag.RecentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            // the customers' names are in UserProfiles
            var ownerIds = recentBookings.Select(b => b.Pet.OwnerId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();

            return View();
        }
    }
}
