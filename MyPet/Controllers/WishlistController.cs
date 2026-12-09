using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The heart button on the shop and the product page: saves a product to the customer's wishlist, or removes it.
    // Wishlist is a junction table (many-to-many between AspNetUsers and Products) with the primary key (UserID, ProductID).
    // The saved products are shown on the shop with the "Saved" filter (/Products?saved=true).
    [Authorize(Roles = "Owner")]
    public class WishlistController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public WishlistController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: /Wishlist/Toggle/7   (returnUrl = the page the heart was on, so the customer stays there)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id, string? returnUrl)
        {
            string userId = _userManager.GetUserId(User)!;

            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id && p.Status == "Active");
            if (product == null)
            {
                return NotFound();
            }

            // already saved -> remove it; not saved -> add it (one row per customer per product)
            var saved = await _context.Wishlists.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == id);
            if (saved != null)
            {
                _context.Wishlists.Remove(saved);
                TempData["Msg"] = product.Name + " is removed from your saved products.";
            }
            else
            {
                _context.Wishlists.Add(new Wishlist { UserId = userId, ProductId = id, AddedAt = DateTime.Now });
                TempData["Msg"] = product.Name + " is saved. See your saved products on the shop.";
            }
            await _context.SaveChangesAsync();

            // back to the same page, only if it is a page of our site (like Login's returnUrl)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Details", "Products", new { id });
        }
    }
}
