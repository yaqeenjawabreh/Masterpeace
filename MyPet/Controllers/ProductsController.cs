using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The shop. Everyone can see it (no [Authorize]): visitors browse, customers buy, save products and write reviews.
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ProductsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Products  or  /Products?category=Food&pet=Cats  or  /Products?saved=true (the customer's saved products)
        public async Task<IActionResult> Index(string? category, string? pet, bool saved = false)
        {
            // only the products that are for sale, with their category
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status == "Active");

            // the filters from the links on the left
            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.Category.Name == category);
            }
            if (!string.IsNullOrEmpty(pet))
            {
                products = products.Where(p => p.PetType == pet);
            }

            // the customer's saved products (the hearts): only for a signed-in pet owner
            await LoadSavedIdsAsync();
            if (saved && User.IsInRole("Owner"))
            {
                string userId = _userManager.GetUserId(User)!;
                products = products.Where(p => _context.Wishlists.Any(w => w.UserId == userId && w.ProductId == p.ProductId));
            }

            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.PetTypes = new List<string> { "Cats", "Dogs", "Birds", "Fish" };
            ViewBag.Category = category;
            ViewBag.Pet = pet;
            ViewBag.Saved = saved;

            return View(await products.OrderBy(p => p.Name).ToListAsync());
        }

        // GET: /Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // the product with everything its page shows
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductOptions)
                .Include(p => p.ProductSpecs)
                .FirstOrDefaultAsync(p => p.ProductId == id && p.Status == "Active");

            if (product == null)
            {
                return NotFound();
            }

            // the published reviews, newest first
            var reviews = await _context.ProductReviews
                .Where(r => r.ProductId == product.ProductId && r.Status == "Published")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // the reviewers' names are in UserProfiles
            var reviewerIds = reviews.Select(r => r.UserId).ToList();
            ViewBag.Reviewers = await _context.UserProfiles
                .Where(u => reviewerIds.Contains(u.UserId))
                .ToListAsync();
            ViewBag.Reviews = reviews;

            // has this customer reviewed it already? (one review per customer per product)
            ViewBag.MyReview = false;
            if (User.IsInRole("Owner"))
            {
                string userId = _userManager.GetUserId(User)!;
                ViewBag.MyReview = await _context.ProductReviews.AnyAsync(r => r.ProductId == product.ProductId && r.UserId == userId);
            }
            await LoadSavedIdsAsync();

            // "You may also like": other products of the same category
            ViewBag.Related = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.CategoryId == product.CategoryId && p.ProductId != product.ProductId && p.Status == "Active")
                .Take(4)
                .ToListAsync();

            return View(product);
        }

        // POST: /Products/AddReview/7   (the same rules as dbo.sp_AddProductReview)
        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, int? rating, string? title, string? body)
        {
            string userId = _userManager.GetUserId(User)!;

            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id && p.Status == "Active");
            if (product == null)
            {
                return NotFound();
            }

            // the checks (the form checks them too, in the browser)
            string? problem = null;
            if (rating == null || rating < 1 || rating > 5) { problem = "Choose a rating from 1 to 5 stars."; }
            else if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 80) { problem = "Give your review a short title (up to 80 characters)."; }
            else if (string.IsNullOrWhiteSpace(body) || body.Trim().Length < 10 || body.Trim().Length > 1000) { problem = "Write 10 to 1000 characters."; }     // CK_ProductReviews_Body
            else if (await _context.ProductReviews.AnyAsync(r => r.ProductId == id && r.UserId == userId)) { problem = "You have already reviewed this product."; }   // UQ_ProductReviews_User
            if (problem != null)
            {
                TempData["Error"] = problem;
                return Redirect(Url.Action("Details", new { id }) + "#reviews");
            }

            // a "Verified purchase" when the customer bought it: the last order (not cancelled) with this product
            var bought = await _context.OrderItems
                .Include(i => i.Order)
                .Where(i => i.ProductId == id && i.Order.UserId == userId && i.Order.Status != "Cancelled")
                .OrderByDescending(i => i.Order.OrderDate)
                .FirstOrDefaultAsync();

            _context.ProductReviews.Add(new ProductReview
            {
                ProductId = id,
                UserId = userId,                       // never from the form
                OrderId = bought?.OrderId,             // IsVerified is a computed column: 1 when OrderID is set
                OptionText = bought?.OptionText,       // what they bought, e.g. "4 kg - Chicken"
                Rating = (byte)rating!.Value,
                Title = title!.Trim(),
                Body = body!.Trim(),
                HelpfulCount = 0,
                Status = "Published",
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();         // the trigger trg_ProductReviews_Rating updates the product's rating

            TempData["Msg"] = "Thank you! Your review is on the page" + (bought != null ? " with \"Verified purchase\"." : ".");
            return Redirect(Url.Action("Details", new { id }) + "#reviews");
        }

        // the ids of the signed-in customer's saved products (to fill the hearts); empty for everyone else
        private async Task LoadSavedIdsAsync()
        {
            var ids = new List<int>();
            if (User.IsInRole("Owner"))
            {
                string userId = _userManager.GetUserId(User)!;
                ids = await _context.Wishlists.Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync();
            }
            ViewBag.SavedIds = ids;
        }
    }
}
