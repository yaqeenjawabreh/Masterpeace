using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // Commissions: customers pay mypet; for every completed booking mypet keeps 10 % and owes the provider the rest.
    // The money is sent OUTSIDE the website (bank transfer or cash); "Mark paid" records it, like dbo.sp_MarkProviderPaid:
    // the provider's completed bookings that are still Due become Paid, with the date (PaidOutAt).
    [Authorize(Roles = "Admin")]
    public class AdminCommissionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminCommissionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminCommissions?type=Clinic
        public async Task<IActionResult> Index(string? type)
        {
            // the providers that get paid (shelters don't: adoption is free)
            IQueryable<Provider> query = _context.Providers.Where(p => p.ProviderType != "Shelter");
            if (type == "Clinic" || type == "DayCare" || type == "Trainer" || type == "Walker")
            {
                query = query.Where(p => p.ProviderType == type);
            }
            var providers = await query.OrderBy(p => p.BusinessName).ToListAsync();

            // every completed booking = one invoice
            var completed = await _context.Bookings.Where(b => b.Status == "Completed").ToListAsync();

            // one row per provider, with the totals of their invoices
            var rows = new List<CommissionRowViewModel>();
            foreach (var p in providers)
            {
                var row = new CommissionRowViewModel { Provider = p };
                foreach (var b in completed)
                {
                    if (b.ProviderId != p.ProviderId)
                    {
                        continue;
                    }
                    row.Invoices++;
                    row.Total = row.Total + b.TotalPrice;
                    row.Commission = row.Commission + b.Commission;
                    row.Payout = row.Payout + b.Payout;
                    if (b.PayoutStatus == "Paid")
                    {
                        row.Paid = row.Paid + b.Payout;
                    }
                    else
                    {
                        row.Due = row.Due + b.Payout;
                    }
                }
                rows.Add(row);
            }

            // the 4 numbers at the top (all the providers, not only the filtered ones)
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            decimal monthTotal = 0, monthCommission = 0, paid = 0, due = 0;
            foreach (var b in completed)
            {
                if (b.BookingDate.Year == today.Year && b.BookingDate.Month == today.Month)
                {
                    monthTotal = monthTotal + b.TotalPrice;
                    monthCommission = monthCommission + b.Commission;
                }
                if (b.PayoutStatus == "Paid")
                {
                    paid = paid + b.Payout;
                }
                else
                {
                    due = due + b.Payout;
                }
            }
            ViewBag.MonthTotal = monthTotal;
            ViewBag.MonthCommission = monthCommission;
            ViewBag.PaidOut = paid;
            ViewBag.Due = due;
            ViewBag.Type = type;
            return View(rows);
        }

        // POST: /AdminCommissions/MarkPaid/9   (mypet has sent the provider their money)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var provider = await _context.Providers.FindAsync(id);
            if (provider == null || provider.ProviderType == "Shelter")
            {
                return NotFound();
            }

            var dueBookings = await _context.Bookings
                .Where(b => b.ProviderId == id && b.Status == "Completed" && b.PayoutStatus == "Due")
                .ToListAsync();
            if (dueBookings.Count == 0)
            {
                TempData["Error"] = "Nothing is due to " + provider.BusinessName + ".";
                return RedirectToAction(nameof(Index));
            }

            // Paid + the date (the CHECK constraint CK_Bookings_PaidOut needs both). After this the trigger
            // trg_Bookings_LockPaidOut stops anyone from changing these bookings' price or status.
            decimal sent = 0;
            foreach (var b in dueBookings)
            {
                b.PayoutStatus = "Paid";
                b.PaidOutAt = DateTime.Now;
                sent = sent + b.Payout;
            }
            await _context.SaveChangesAsync();

            TempData["Msg"] = dueBookings.Count + " invoice(s) of " + provider.BusinessName + " are marked paid: "
                            + sent.ToString("0.00") + " JD sent to the provider.";
            return RedirectToAction(nameof(Index));
        }
    }
}
