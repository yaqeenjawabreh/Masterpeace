using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The admin checks the reviews:
    //   tab "services"  Reviews: clinics, day care, training, walking, adoption, the shop, the website
    //                   (Pending -> Published or Hidden; a provider's rating counts every review that is not Hidden)
    //   tab "products"  ProductReviews: Published or Hidden (a product's rating counts the Published ones)
    // The triggers trg_Reviews_UpdateRating and trg_ProductReviews_Rating work out the ratings again by themselves.
    [Authorize(Roles = "Admin")]
    public class AdminReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminReviews?tab=products&status=Hidden
        public async Task<IActionResult> Index(string? tab, string? status)
        {
            if (tab == "products")
            {
                IQueryable<ProductReview> query = _context.ProductReviews.Include(r => r.Product);
                if (status == "Published" || status == "Hidden")
                {
                    query = query.Where(r => r.Status == status);
                }
                var productReviews = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
                ViewBag.ProductReviews = productReviews;
                await LoadNamesAsync(productReviews.Select(r => r.UserId).ToList());
            }
            else
            {
                IQueryable<Review> query = _context.Reviews.Include(r => r.Provider);
                if (status == "Pending" || status == "Published" || status == "Hidden")
                {
                    query = query.Where(r => r.Status == status);
                }
                var reviews = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
                ViewBag.Reviews = reviews;
                await LoadNamesAsync(reviews.Select(r => r.UserId).ToList());
            }

            ViewBag.Tab = tab == "products" ? "products" : "services";
            ViewBag.Status = status;
            ViewBag.PendingCount = await _context.Reviews.CountAsync(r => r.Status == "Pending");
            return View();
        }

        // POST: /AdminReviews/SetStatus/4   (status = Published or Hidden)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, string status)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            if (status != "Published" && status != "Hidden")
            {
                return BadRequest();
            }
            review.Status = status;
            await _context.SaveChangesAsync();          // trg_Reviews_UpdateRating

            TempData["Msg"] = "The review is " + status.ToLower() + "." + (status == "Hidden" && review.ProviderId != null ? " It no longer counts in the provider's rating." : "");
            return RedirectToAction(nameof(Index), new { tab = "services" });
        }

        // POST: /AdminReviews/SetProductStatus/2   (status = Published or Hidden)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetProductStatus(int id, string status)
        {
            var review = await _context.ProductReviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            if (status != "Published" && status != "Hidden")
            {
                return BadRequest();
            }
            review.Status = status;
            await _context.SaveChangesAsync();          // trg_ProductReviews_Rating

            TempData["Msg"] = "The product review is " + status.ToLower() + ".";
            return RedirectToAction(nameof(Index), new { tab = "products" });
        }

        // the reviewers' names are in UserProfiles
        private async Task LoadNamesAsync(List<string> userIds)
        {
            ViewBag.Customers = await _context.UserProfiles.Where(u => userIds.Contains(u.UserId)).ToListAsync();
        }
    }
}
