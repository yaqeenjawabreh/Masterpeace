using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The 4 booked services in ONE controller. The service is the provider's type (Providers.ProviderType):
    //   /Services?type=Clinic          the clinics      (also DayCare, Trainer, Walker)   anyone can see the list
    //   /Services/Book/1               book provider 1                                      pet owners only
    //   /Services/Confirmation/1013    the booking that was just made
    // A shelter is not booked: adoption has its own pages.
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ServicesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Services?type=Clinic&gov=2&sort=price
        public async Task<IActionResult> Index(string type, int? gov, string? sort)
        {
            if (type != "Clinic" && type != "DayCare" && type != "Trainer" && type != "Walker")
            {
                return NotFound();
            }

            // the providers of this type that have a price and whose account is Active (UserProfiles.Status).
            // The query is built step by step; it runs only at ToListAsync().
            IQueryable<Provider> query = _context.Providers
                .Include(p => p.Area)
                .ThenInclude(a => a.Governorate)
                .Where(p => p.ProviderType == type && p.Price != null)
                .Where(p => _context.UserProfiles.Any(u => u.UserId == p.UserId && u.Status == "Active"));

            // the "City" filter
            if (gov != null)
            {
                query = query.Where(p => p.Area.GovernorateId == gov);
            }

            // the "Sort by" list
            if (sort == "name")
            {
                query = query.OrderBy(p => p.BusinessName);
            }
            else if (sort == "price")
            {
                query = query.OrderBy(p => p.Price);
            }
            else
            {
                query = query.OrderByDescending(p => p.AvgRating).ThenByDescending(p => p.ReviewCount);
            }

            ViewBag.Type = type;
            ViewBag.Gov = gov;
            ViewBag.Sort = sort;
            ViewBag.Governorates = await _context.Governorates
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem { Value = g.GovernorateId.ToString(), Text = g.Name })
                .ToListAsync();

            return View(await query.ToListAsync());
        }

        // GET: /Services/Book/1?date=2026-11-25   (date = the day to show the times of; tomorrow when empty)
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Book(int id, DateTime? date)
        {
            var provider = await GetBookableProviderAsync(id);
            if (provider == null)
            {
                return NotFound();
            }

            var model = new BookingViewModel();
            model.BookingDate = date ?? DateTime.Today.AddDays(1);

            await LoadBookingPageAsync(provider, model.BookingDate.Value);
            return View(model);
        }

        // POST: /Services/Book/1   (all the booking rules are checked here, on the server)
        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int id, BookingViewModel model)
        {
            var provider = await GetBookableProviderAsync(id);
            if (provider == null)
            {
                return NotFound();
            }
            string userId = _userManager.GetUserId(User)!;

            // 1) the pet must be one of the customer's OWN pets (the id comes from the form, so check it)
            Pet? pet = null;
            if (model.PetId != null)
            {
                pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == model.PetId && p.OwnerId == userId);
                if (pet == null)
                {
                    ModelState.AddModelError("PetId", "Please choose one of your pets.");
                }
                else if (provider.ProviderType == "Walker" && pet.PetType != "Dog")
                {
                    ModelState.AddModelError("PetId", "Walks are for dogs only.");
                }
            }

            // 2) the fields each service needs, and how long the visit is (in minutes)
            int minutes = 0;
            if (provider.ProviderType == "Clinic")
            {
                if (string.IsNullOrEmpty(model.Reason))
                {
                    ModelState.AddModelError("Reason", "Please choose the reason for the visit.");
                }
                minutes = provider.SlotMinutes;                 // the clinic's appointment length (30 min)
            }
            else if (provider.ProviderType == "DayCare")
            {
                if (model.Hours == null || model.Hours < 1 || model.Hours > 10)
                {
                    ModelState.AddModelError("Hours", "Choose 1 to 10 hours.");
                }
                else
                {
                    minutes = model.Hours.Value * 60;
                }
            }
            else if (provider.ProviderType == "Trainer")
            {
                if (model.SessionType != "Private session" && model.SessionType != "Group session")
                {
                    ModelState.AddModelError("SessionType", "Please choose the session type.");
                }
                minutes = 60;                                   // every session is 60 minutes
            }
            else
            {
                // Walker
                if (model.DurationMinutes != 30 && model.DurationMinutes != 60)
                {
                    ModelState.AddModelError("DurationMinutes", "A walk is 30 or 60 minutes.");
                }
                else
                {
                    minutes = model.DurationMinutes.Value;
                }
                if (string.IsNullOrWhiteSpace(model.PickupAddress))
                {
                    ModelState.AddModelError("PickupAddress", "Enter the pickup address.");
                }
            }

            // 3) the card (the same checks as Checkout). Only the last 4 digits are saved.
            string cardDigits = (model.CardNumber ?? "").Replace(" ", "");
            if (cardDigits.Length != 16 || !cardDigits.All(char.IsDigit))
            {
                ModelState.AddModelError("CardNumber", "Enter the 16 digits of the card.");
            }
            if (!IsValidExpiry(model.Expiry))
            {
                ModelState.AddModelError("Expiry", "Use MM/YY, and a card that has not expired.");
            }
            if (model.Cvv == null || model.Cvv.Length < 3 || model.Cvv.Length > 4 || !model.Cvv.All(char.IsDigit))
            {
                ModelState.AddModelError("Cvv", "3 or 4 digits.");
            }

            // 4) the date and the time (opening hours, days off, notice, free time)
            if (model.BookingDate != null && model.StartTime != null && minutes > 0)
            {
                string? timeProblem = await CheckTimeAsync(provider, model.BookingDate.Value, model.StartTime.Value, minutes);
                if (timeProblem != null)
                {
                    ModelState.AddModelError("StartTime", timeProblem);
                }

                // the pet can't be in two places at once (e.g. at the clinic and at training at 10:00)
                if (pet != null)
                {
                    DateOnly day = DateOnly.FromDateTime(model.BookingDate.Value);
                    TimeOnly start = model.StartTime.Value;
                    TimeOnly end = start.AddMinutes(minutes);
                    bool petBusy = await _context.Bookings.AnyAsync(b => b.PetId == pet.PetId
                        && b.BookingDate == day
                        && b.Status == "Confirmed"
                        && b.StartTime < end && start < b.EndTime);
                    if (petBusy)
                    {
                        ModelState.AddModelError("StartTime", pet.Name + " already has a booking at this time.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadBookingPageAsync(provider, model.BookingDate ?? DateTime.Today.AddDays(1));
                return View(model);
            }

            // 5) the final price (paid now, nothing is paid at the visit)
            decimal price = provider.Price!.Value;
            decimal total = price;                                          // clinic fee / training session
            if (provider.ProviderType == "DayCare")
            {
                total = price * model.Hours!.Value;                         // price per hour x hours
            }
            else if (provider.ProviderType == "Walker")
            {
                total = price * (model.DurationMinutes!.Value / 30);        // price per 30 minutes
            }

            // 6) save the booking. UserId is not a column: the customer is the pet's owner.
            var booking = new Booking
            {
                PetId = pet!.PetId,
                ProviderId = provider.ProviderId,
                BookingDate = DateOnly.FromDateTime(model.BookingDate!.Value),
                StartTime = model.StartTime!.Value,
                Notes = model.Notes,
                TotalPrice = total,
                CardLast4 = cardDigits.Substring(12, 4),
                Status = "Confirmed",
                PayoutStatus = "Due",                                       // mypet still owes the provider
                CreatedAt = DateTime.Now
            };

            // only the fields of this service (the others stay NULL). EndTime is worked out by the database.
            if (provider.ProviderType == "DayCare")
            {
                booking.Hours = model.Hours;
            }
            else
            {
                booking.DurationMinutes = (short)minutes;
            }
            if (provider.ProviderType == "Clinic")
            {
                booking.Reason = model.Reason;
            }
            if (provider.ProviderType == "Trainer")
            {
                booking.SessionType = model.SessionType;
            }
            if (provider.ProviderType == "Walker")
            {
                booking.PickupAddress = model.PickupAddress;
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();          // the trigger writes the first row of BookingStatusLog

            return RedirectToAction(nameof(Confirmation), new { id = booking.BookingId });
        }

        // GET: /Services/Confirmation/1013   (only the customer's own booking)
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Confirmation(int id)
        {
            string userId = _userManager.GetUserId(User)!;
            var booking = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Pet.OwnerId == userId);
            if (booking == null)
            {
                return NotFound();
            }
            return View(booking);
        }

        // ---------------------------------------------------------------------------------------------

        // A provider that can be booked: not a shelter, has a price, and the account is Active. Otherwise null.
        private async Task<Provider?> GetBookableProviderAsync(int id)
        {
            var provider = await _context.Providers
                .Include(p => p.Area)
                .ThenInclude(a => a.Governorate)
                .FirstOrDefaultAsync(p => p.ProviderId == id);
            if (provider == null || provider.ProviderType == "Shelter" || provider.Price == null)
            {
                return null;
            }

            var profile = await _context.UserProfiles.FindAsync(provider.UserId);
            if (profile == null || profile.Status != "Active")
            {
                return null;
            }
            return provider;
        }

        // The time rules of a booking. Returns the problem as a message, or null when the time is fine.
        private async Task<string?> CheckTimeAsync(Provider provider, DateTime date, TimeOnly start, int minutes)
        {
            DateOnly day = DateOnly.FromDateTime(date);
            TimeOnly end = start.AddMinutes(minutes);

            // a) not in the past, and not sooner than the provider's notice (e.g. at least 2 hours from now)
            DateTime startsAt = date.Date + start.ToTimeSpan();
            if (startsAt < DateTime.Now.AddHours(provider.MinNoticeHours))
            {
                return "This time is in the past or too soon: " + provider.BusinessName + " needs "
                     + provider.MinNoticeHours + " hours' notice.";
            }

            // b) open on that day of the week (ProviderHours) and not a day off (ProviderDaysOff)
            string dayCode = date.DayOfWeek.ToString().Substring(0, 3);    // "Saturday" -> "Sat", like ProviderHours.DayCode
            var hours = await _context.ProviderHours
                .FirstOrDefaultAsync(h => h.ProviderId == provider.ProviderId && h.DayCode == dayCode);
            bool dayOff = await _context.ProviderDaysOffs
                .AnyAsync(d => d.ProviderId == provider.ProviderId && d.OffDate == day);
            if (hours == null || !hours.IsOpen || dayOff)
            {
                return provider.BusinessName + " is closed on this date. Please choose another day.";
            }

            // c) starts and ends inside the opening hours (end <= start means it went past midnight)
            if (start < hours.OpenTime || end > hours.CloseTime || end <= start)
            {
                return "The visit must start and end inside the opening hours ("
                     + hours.OpenTime.ToString("h:mm tt") + " - " + hours.CloseTime.ToString("h:mm tt") + ").";
            }

            // d) nobody has booked this time (day care takes many pets at once, so it is not checked)
            if (provider.ProviderType != "DayCare")
            {
                bool taken = await _context.Bookings.AnyAsync(b => b.ProviderId == provider.ProviderId
                    && b.BookingDate == day
                    && b.Status == "Confirmed"
                    && b.StartTime < end && start < b.EndTime);                // the two times overlap
                if (taken)
                {
                    return "This time is already booked. Please choose another time.";
                }
            }

            return null;
        }

        // What the Book page shows besides the form: the provider, the pets, the opening hours and the day's times.
        private async Task LoadBookingPageAsync(Provider provider, DateTime date)
        {
            string userId = _userManager.GetUserId(User)!;
            ViewBag.Provider = provider;

            // the customer's pets (a walk is for dogs only)
            IQueryable<Pet> pets = _context.Pets.Where(p => p.OwnerId == userId);
            if (provider.ProviderType == "Walker")
            {
                pets = pets.Where(p => p.PetType == "Dog");
            }
            ViewBag.Pets = await pets.OrderBy(p => p.Name).ToListAsync();

            // the week's opening hours, shown on the page
            ViewBag.Week = await _context.ProviderHours
                .Where(h => h.ProviderId == provider.ProviderId)
                .ToListAsync();

            // the buttons of the day: every 30 minutes (60 for training and day care), from opening to closing
            int step = 30;
            if (provider.ProviderType == "Clinic")
            {
                step = provider.SlotMinutes;
            }
            else if (provider.ProviderType == "Trainer" || provider.ProviderType == "DayCare")
            {
                step = 60;
            }

            var times = new List<TimeOnly>();        // all the times of the day
            var notFree = new List<TimeOnly>();      // the ones that can't be booked (taken, too soon)

            string dayCode = date.DayOfWeek.ToString().Substring(0, 3);
            var hours = await _context.ProviderHours
                .FirstOrDefaultAsync(h => h.ProviderId == provider.ProviderId && h.DayCode == dayCode);
            bool dayOff = await _context.ProviderDaysOffs
                .AnyAsync(d => d.ProviderId == provider.ProviderId && d.OffDate == DateOnly.FromDateTime(date));

            if (hours == null || !hours.IsOpen || dayOff)
            {
                ViewBag.Closed = provider.BusinessName + " is closed on this date. Please choose another day.";
            }
            else
            {
                TimeOnly time = hours.OpenTime;
                TimeOnly end = time.AddMinutes(step);
                while (end > time && end <= hours.CloseTime)        // (end > time stops at midnight too)
                {
                    times.Add(time);

                    // the same rules as the POST decide which buttons are greyed out
                    if (await CheckTimeAsync(provider, date, time, step) != null)
                    {
                        notFree.Add(time);
                    }

                    time = end;
                    end = time.AddMinutes(step);
                }
            }

            ViewBag.Times = times;
            ViewBag.NotFree = notFree;
        }

        // "MM/YY", e.g. "08/28": a real month, and the card works until the end of that month (same as Checkout)
        private bool IsValidExpiry(string? expiry)
        {
            if (expiry == null || expiry.Length != 5 || expiry[2] != '/')
            {
                return false;
            }
            if (!int.TryParse(expiry.Substring(0, 2), out int month) || !int.TryParse(expiry.Substring(3, 2), out int year))
            {
                return false;
            }
            if (month < 1 || month > 12)
            {
                return false;
            }
            DateTime firstDayAfter = new DateTime(2000 + year, month, 1).AddMonths(1);
            return firstDayAfter > DateTime.Now;
        }
    }
}
