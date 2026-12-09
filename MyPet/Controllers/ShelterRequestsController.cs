using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The shelter answers adoption requests (the same rules as sp_ReviewAdoption and sp_CompleteAdoption):
    //   Approve  Pending -> Approved, with a visit time inside the opening hours; the pet goes on hold (Pending)
    //   Decline  Pending -> Declined, with the reason the family sees
    //   Complete Approved -> Adopted after the visit; the pet is Adopted and every other open request for it is declined
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ShelterRequestsController : ProviderBaseController
    {
        // the reasons a shelter can give when it declines (the family sees the chosen one, plus the note)
        private readonly string[] _declineReasons = { "This home is not the right match", "We need more information", "This pet has found a home" };

        public ShelterRequestsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ShelterRequests?tab=visits   (tab = new, visits, closed or all)
        public async Task<IActionResult> Index(string? tab)
        {
            var shelter = await GetShelterAsync();
            if (shelter == null)
            {
                return NotFound();
            }
            ViewBag.Provider = shelter;

            // only the requests for THIS shelter's pets
            var requests = await _context.AdoptionRequests
                .Include(r => r.ShelterPet)
                .Include(r => r.User)
                .Where(r => r.ShelterPet.ShelterId == shelter.ProviderId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            // the numbers and the tab
            DateTime today = DateTime.Today;
            var list = new List<AdoptionRequest>();
            int newCount = 0, visitCount = 0, adoptedThisMonth = 0;
            foreach (var r in requests)
            {
                bool isClosed = r.Status == "Declined" || r.Status == "Withdrawn" || r.Status == "Adopted";
                if (r.Status == "Pending") { newCount++; }
                if (r.Status == "Approved") { visitCount++; }
                if (r.Status == "Adopted" && r.ClosedAt != null && r.ClosedAt.Value.Year == today.Year && r.ClosedAt.Value.Month == today.Month) { adoptedThisMonth++; }

                if (tab == "all"
                    || (tab == "visits" && r.Status == "Approved")
                    || (tab == "closed" && isClosed)
                    || ((tab == null || tab == "new") && r.Status == "Pending"))
                {
                    list.Add(r);
                }
            }
            ViewBag.NewCount = newCount;
            ViewBag.VisitCount = visitCount;
            ViewBag.AdoptedThisMonth = adoptedThisMonth;
            ViewBag.PetsAvailable = await _context.ShelterPets.CountAsync(p => p.ShelterId == shelter.ProviderId && p.Status == "Available");

            // the families' names are in UserProfiles
            var familyIds = list.Select(r => r.UserId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => familyIds.Contains(u.UserId)).ToListAsync();

            ViewBag.Tab = tab ?? "new";
            ViewBag.DeclineReasons = _declineReasons;
            return View(list);
        }

        // POST: /ShelterRequests/Approve/2   (visitAt from <input type="datetime-local">)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, DateTime? visitAt)
        {
            var shelter = await GetShelterAsync();
            var request = await GetRequestAsync(shelter, id);
            if (shelter == null || request == null)
            {
                return NotFound();
            }
            if (request.Status != "Pending" || request.ShelterPet.Status == "Adopted")
            {
                TempData["Error"] = "This request was already answered.";
                return RedirectToAction(nameof(Index));
            }

            string? problem = await CheckVisitAsync(shelter, visitAt);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction(nameof(Index));
            }

            // the request has its visit, and the pet is on hold until then (both saved together)
            request.Status = "Approved";
            request.VisitAt = visitAt;
            request.ShelterPet.Status = "Pending";
            await _context.SaveChangesAsync();

            TempData["Msg"] = "Approved. The visit to meet " + request.ShelterPet.Name + " is on "
                            + visitAt!.Value.ToString("ddd, MMM d 'at' h:mm tt") + ". The family sees it on My adoptions.";
            return RedirectToAction(nameof(Index), new { tab = "visits" });
        }

        // POST: /ShelterRequests/Decline/2
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id, string? reason, string? note)
        {
            var shelter = await GetShelterAsync();
            var request = await GetRequestAsync(shelter, id);
            if (shelter == null || request == null)
            {
                return NotFound();
            }
            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request was already answered.";
                return RedirectToAction(nameof(Index));
            }
            if (reason == null || !_declineReasons.Contains(reason))
            {
                TempData["Error"] = "Choose a reason for the family.";
                return RedirectToAction(nameof(Index));
            }

            // the reason, then the note if there is one: "This home is not the right match: ..." (at most 200 characters)
            string closeReason = reason;
            if (!string.IsNullOrWhiteSpace(note))
            {
                closeReason = reason + ": " + note.Trim();
            }
            if (closeReason.Length > 200)
            {
                closeReason = closeReason.Substring(0, 200);
            }

            request.Status = "Declined";
            request.ClosedAt = DateTime.Now;
            request.CloseReason = closeReason;
            await _context.SaveChangesAsync();

            TempData["Msg"] = "The request for " + request.ShelterPet.Name + " is declined. The family sees your reason.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShelterRequests/Complete/7   (after the visit: the pet goes home with this family)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var shelter = await GetShelterAsync();
            var request = await GetRequestAsync(shelter, id);
            if (shelter == null || request == null)
            {
                return NotFound();
            }
            if (request.Status != "Approved" || request.VisitAt > DateTime.Now)
            {
                TempData["Error"] = "Only an approved request whose visit has happened can be completed.";
                return RedirectToAction(nameof(Index), new { tab = "visits" });
            }

            // 1) this family adopts the pet
            request.Status = "Adopted";
            request.ClosedAt = DateTime.Now;
            request.ShelterPet.Status = "Adopted";

            // 2) every other open request for the same pet is declined (a declined request has no visit: VisitAt = null)
            var others = await _context.AdoptionRequests
                .Where(r => r.ShelterPetId == request.ShelterPetId && r.RequestId != request.RequestId
                    && (r.Status == "Pending" || r.Status == "Approved"))
                .ToListAsync();
            foreach (var other in others)
            {
                other.Status = "Declined";
                other.VisitAt = null;
                other.ClosedAt = DateTime.Now;
                other.CloseReason = "This pet has found a home";
            }

            await _context.SaveChangesAsync();          // all the changes together, in one transaction

            TempData["Msg"] = request.ShelterPet.Name + " has found a home!" + (others.Count > 0 ? " " + others.Count + " other request(s) were declined." : "");
            return RedirectToAction(nameof(Index), new { tab = "closed" });
        }

        // ---------------------------------------------------------------------------------------------

        // The visit rules: in the future, on an open day that is not a day off, 30 minutes inside the opening hours.
        // Returns the problem, or null when the time is fine.
        private async Task<string?> CheckVisitAsync(Provider shelter, DateTime? visitAt)
        {
            if (visitAt == null || visitAt <= DateTime.Now)
            {
                return "Choose a visit time in the future.";
            }

            DateOnly day = DateOnly.FromDateTime(visitAt.Value);
            TimeOnly start = TimeOnly.FromDateTime(visitAt.Value);
            TimeOnly end = start.AddMinutes(30);
            string dayCode = visitAt.Value.DayOfWeek.ToString().Substring(0, 3);

            var hours = await _context.ProviderHours.FirstOrDefaultAsync(h => h.ProviderId == shelter.ProviderId && h.DayCode == dayCode);
            bool dayOff = await _context.ProviderDaysOffs.AnyAsync(d => d.ProviderId == shelter.ProviderId && d.OffDate == day);
            if (hours == null || !hours.IsOpen || dayOff)
            {
                return "The shelter is closed on " + day.ToString("ddd, MMM d") + ". Choose another day.";
            }
            if (start < hours.OpenTime || end > hours.CloseTime || end <= start)
            {
                return "The visit (30 minutes) must be inside the opening hours: "
                     + hours.OpenTime.ToString("h:mm tt") + " - " + hours.CloseTime.ToString("h:mm tt") + ".";
            }
            return null;
        }

        // a request for one of THIS shelter's pets, with the pet
        private async Task<AdoptionRequest?> GetRequestAsync(Provider? shelter, int id)
        {
            if (shelter == null)
            {
                return null;
            }
            return await _context.AdoptionRequests
                .Include(r => r.ShelterPet)
                .FirstOrDefaultAsync(r => r.RequestId == id && r.ShelterPet.ShelterId == shelter.ProviderId);
        }

        // the signed-in provider, if it is a shelter
        private async Task<Provider?> GetShelterAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers.FirstOrDefaultAsync(p => p.UserId == userId && p.ProviderType == "Shelter");
        }
    }
}
