using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // Every adoption request, of every shelter. The admin only follows them: each shelter decides who adopts
    // (on its own dashboard: ShelterRequestsController).
    [Authorize(Roles = "Admin")]
    public class AdminAdoptionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminAdoptionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminAdoptions?status=Pending
        public async Task<IActionResult> Index(string? status)
        {
            IQueryable<AdoptionRequest> query = _context.AdoptionRequests
                .Include(r => r.User)
                .Include(r => r.ShelterPet)
                .ThenInclude(p => p.Shelter)
                .ThenInclude(s => s.Area);

            if (status == "Pending" || status == "Approved" || status == "Adopted" || status == "Declined" || status == "Withdrawn")
            {
                query = query.Where(r => r.Status == status);
            }

            var requests = await query.OrderByDescending(r => r.RequestedAt).ToListAsync();
            var ids = requests.Select(r => r.UserId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ids.Contains(u.UserId)).ToListAsync();

            // the waiting ones: more than 3 days without an answer (the families are told "2 to 3 days")
            ViewBag.Late = await _context.AdoptionRequests.CountAsync(r => r.Status == "Pending" && r.RequestedAt < DateTime.Now.AddDays(-3));
            ViewBag.Status = status;
            return View(requests);
        }
    }
}
