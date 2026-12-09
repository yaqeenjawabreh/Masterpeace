using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // When pet owners can book the provider: the weekly hours (ProviderHours), the days off (ProviderDaysOff)
    // and the booking rules (Providers.SlotMinutes, Providers.MinNoticeHours).
    // Bookings already confirmed are not changed.
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderAvailabilityController : ProviderBaseController
    {
        // the days in order (the same codes as ProviderHours.DayCode)
        private readonly string[] _days = { "Sat", "Sun", "Mon", "Tue", "Wed", "Thu", "Fri" };

        // the choices of the two booking rules
        private readonly int[] _slotChoices = { 20, 30, 45, 60 };
        private readonly int[] _noticeChoices = { 0, 1, 2, 12, 24 };

        public ProviderAvailabilityController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderAvailability
        public async Task<IActionResult> Index()
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }
            await LoadPageAsync(provider);
            return View(GetWeek(provider));
        }

        // POST: /ProviderAvailability   (the 7 days and the rules come from the form: IFormCollection)
        //   on-Sat = "true" when the day is open, open-Sat = "09:00", close-Sat = "21:00", ... slot = "30", notice = "2"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(IFormCollection form)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            var week = GetWeek(provider);           // the rows of the 7 days (the new ones are added below)
            foreach (var day in week)
            {
                bool isOpen = form["on-" + day.DayCode] == "true";        // a checked switch sends "true"
                bool openOk = TimeOnly.TryParse(form["open-" + day.DayCode], out TimeOnly open);
                bool closeOk = TimeOnly.TryParse(form["close-" + day.DayCode], out TimeOnly close);

                day.IsOpen = isOpen;
                if (openOk && closeOk && close > open)
                {
                    day.OpenTime = open;
                    day.CloseTime = close;
                }
                else if (isOpen)
                {
                    // an open day needs real hours (the table also has CHECK (CloseTime > OpenTime))
                    ModelState.AddModelError("", day.DayCode + ": the closing time must be after the opening time.");
                }
            }

            // the minimum notice (all types) and the appointment length (clinics only)
            if (int.TryParse(form["notice"], out int notice) && _noticeChoices.Contains(notice))
            {
                provider.MinNoticeHours = (byte)notice;
            }
            if (provider.ProviderType == "Clinic" && int.TryParse(form["slot"], out int slot) && _slotChoices.Contains(slot))
            {
                provider.SlotMinutes = (byte)slot;
            }

            if (!ModelState.IsValid)
            {
                // show the page again with what was typed (nothing is saved)
                await LoadPageAsync(provider);
                return View(week);
            }

            await _context.SaveChangesAsync();      // the changed days, the new days and the rules, together
            TempData["Msg"] = "Availability saved. New bookings follow these hours.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ProviderAvailability/AddDayOff   (offDate and reason from the small form)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddDayOff(DateTime? offDate, string? reason)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            if (offDate == null || offDate.Value.Date < DateTime.Today)
            {
                TempData["Error"] = "Choose a date from today on.";
                return RedirectToAction(nameof(Index));
            }
            DateOnly day = DateOnly.FromDateTime(offDate.Value);

            // one row per provider per date (UNIQUE (ProviderID, OffDate))
            bool exists = await _context.ProviderDaysOffs.AnyAsync(d => d.ProviderId == provider.ProviderId && d.OffDate == day);
            if (exists)
            {
                TempData["Error"] = day.ToString("MMM d") + " is already a day off.";
                return RedirectToAction(nameof(Index));
            }

            if (reason != null && reason.Length > 100)
            {
                reason = reason.Substring(0, 100);       // Reason is NVARCHAR(100)
            }
            _context.ProviderDaysOffs.Add(new ProviderDaysOff
            {
                ProviderId = provider.ProviderId,
                OffDate = day,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
            });
            await _context.SaveChangesAsync();

            // the bookings already made on that day are not cancelled by themselves: tell the provider
            int booked = await _context.Bookings.CountAsync(b => b.ProviderId == provider.ProviderId && b.BookingDate == day && b.Status == "Confirmed");
            TempData["Msg"] = day.ToString("MMM d") + " is a day off now: no new bookings that day.";
            if (booked > 0)
            {
                TempData["Msg"] = TempData["Msg"] + " You still have " + booked + " confirmed booking(s) that day: cancel them on Appointments.";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /ProviderAvailability/RemoveDayOff/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveDayOff(int id)
        {
            var provider = await GetProviderAsync();
            if (provider == null)
            {
                return NotFound();
            }

            // only a day off of THIS provider
            var dayOff = await _context.ProviderDaysOffs.FirstOrDefaultAsync(d => d.DayOffId == id && d.ProviderId == provider.ProviderId);
            if (dayOff == null)
            {
                return NotFound();
            }

            _context.ProviderDaysOffs.Remove(dayOff);
            await _context.SaveChangesAsync();
            TempData["Msg"] = dayOff.OffDate.ToString("MMM d") + " is open again.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------------------------------------

        // The 7 days in order, Sat to Fri. A day the provider has no row for yet gets a new row (closed, 9 to 5),
        // added to the DbContext: it is saved with the next SaveChangesAsync.
        private List<ProviderHour> GetWeek(Provider provider)
        {
            var week = new List<ProviderHour>();
            foreach (var code in _days)
            {
                var row = provider.ProviderHours.FirstOrDefault(h => h.DayCode == code);
                if (row == null)
                {
                    row = new ProviderHour
                    {
                        ProviderId = provider.ProviderId,
                        DayCode = code,
                        IsOpen = false,
                        OpenTime = new TimeOnly(9, 0),
                        CloseTime = new TimeOnly(17, 0)
                    };
                    provider.ProviderHours.Add(row);
                }
                week.Add(row);
            }
            return week;
        }

        // the rest of the page: the provider (for the layout), the coming days off and the rule choices
        private async Task LoadPageAsync(Provider provider)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            ViewBag.Provider = provider;
            ViewBag.DaysOff = await _context.ProviderDaysOffs
                .Where(d => d.ProviderId == provider.ProviderId && d.OffDate >= today)
                .OrderBy(d => d.OffDate)
                .ToListAsync();
            ViewBag.SlotChoices = _slotChoices;
            ViewBag.NoticeChoices = _noticeChoices;
        }

        // the signed-in provider, with the weekly hours
        private async Task<Provider?> GetProviderAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers
                .Include(p => p.ProviderHours)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }
    }
}
