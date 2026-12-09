using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // My adoptions: the family's adoption requests, and Withdraw.
    // Status of a request: Pending (the shelter is reading it) -> Approved (a visit is booked) -> Adopted,
    // or Declined (by the shelter) / Withdrawn (by the family).
    [Authorize(Roles = "Owner")]
    public class MyAdoptionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MyAdoptionsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /MyAdoptions?tab=closed   (tab = active or closed)
        public async Task<IActionResult> Index(string? tab)
        {
            string userId = _userManager.GetUserId(User)!;
            ViewBag.FullName = (await _context.UserProfiles.FindAsync(userId))?.FullName ?? "";

            var requests = await _context.AdoptionRequests
                .Include(r => r.ShelterPet)
                .ThenInclude(p => p.Shelter)
                .ThenInclude(s => s.Area)
                .ThenInclude(a => a.Governorate)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            // Active = still open (Pending, Approved); Closed = Adopted, Declined, Withdrawn
            var active = requests.Where(r => r.Status == "Pending" || r.Status == "Approved").ToList();
            var closed = requests.Where(r => r.Status != "Pending" && r.Status != "Approved").ToList();

            ViewBag.ActiveCount = active.Count;
            ViewBag.ClosedCount = closed.Count;

            if (tab == "closed")
            {
                ViewBag.Tab = "closed";
                return View(closed);
            }
            ViewBag.Tab = "active";
            return View(active);
        }

        // POST: /MyAdoptions/Withdraw/7   (reason = optional, the shelter sees it)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int id, string? reason)
        {
            string userId = _userManager.GetUserId(User)!;

            // only the family's own request
            var request = await _context.AdoptionRequests
                .Include(r => r.ShelterPet)
                .FirstOrDefaultAsync(r => r.RequestId == id && r.UserId == userId);
            if (request == null)
            {
                return NotFound();
            }
            if (request.Status != "Pending" && request.Status != "Approved")
            {
                TempData["Error"] = "This request is already closed.";
                return RedirectToAction(nameof(Index));
            }

            bool hadVisit = request.Status == "Approved";

            // a closed request always says when (the CHECK constraint CK_AdoptionRequests_Closed)
            request.Status = "Withdrawn";
            request.ClosedAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(reason))
            {
                reason = reason.Trim();
                if (reason.Length > 200)
                {
                    reason = reason.Substring(0, 200);        // CloseReason is NVARCHAR(200)
                }
                request.CloseReason = reason;
            }

            // the pet was on hold for this family's visit: it is available again,
            // unless another family also has a visit booked
            if (hadVisit && request.ShelterPet.Status == "Pending")
            {
                bool otherVisit = await _context.AdoptionRequests.AnyAsync(r => r.ShelterPetId == request.ShelterPetId
                    && r.RequestId != request.RequestId
                    && r.Status == "Approved");
                if (!otherVisit)
                {
                    request.ShelterPet.Status = "Available";
                }
            }

            await _context.SaveChangesAsync();      // both changes are saved together, in one transaction

            TempData["Msg"] = "Your request for " + request.ShelterPet.Name + " is withdrawn. The shelter has been told.";
            return RedirectToAction(nameof(Index), new { tab = "closed" });
        }
    }
}
