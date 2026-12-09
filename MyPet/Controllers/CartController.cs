using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The shopping cart. Only signed-in customers (role Owner) have one.
    // Each line is a row in CartItems for the signed-in user (one row per product).
    [Authorize(Roles = "Owner")]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CartController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User)!;   // the signed-in customer (never taken from the form)

            var items = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.AddedAt)
                .ToListAsync();

            return View(items);
        }

        // POST: /Cart/Add   (the "Add to cart" form on the product page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity, List<int> optionIds)
        {
            var product = await _context.Products
                .Include(p => p.ProductOptions)
                .FirstOrDefaultAsync(p => p.ProductId == productId && p.Status == "Active");

            if (product == null)
            {
                return NotFound();
            }

            // 1 to 20, and not more than what is in stock
            if (quantity < 1) { quantity = 1; }
            if (quantity > 20) { quantity = 20; }
            if (quantity > product.Stock)
            {
                TempData["Error"] = "Only " + product.Stock + " of " + product.Name + " left in stock.";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            // the chosen options, in the order of the groups on the page (Size, then Flavour ...)
            var chosen = new List<ProductOption>();
            foreach (int optionId in optionIds)
            {
                var option = product.ProductOptions.FirstOrDefault(o => o.OptionId == optionId);
                if (option != null)
                {
                    chosen.Add(option);
                }
            }

            // one choice for every group of options
            int groups = product.ProductOptions.Select(o => o.OptionName).Distinct().Count();
            if (chosen.Count != groups)
            {
                TempData["Error"] = "Please choose every option of the product.";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            // the price: an option with its own price (e.g. a bigger bag) replaces the product's price
            decimal unitPrice = product.Price;
            foreach (var option in chosen)
            {
                if (option.Price != null)
                {
                    unitPrice = option.Price.Value;
                }
            }
            string? optionText = chosen.Count > 0 ? string.Join(" - ", chosen.Select(o => o.Value)) : null;

            // one line per product: add it, or change the line that is already there
            string userId = _userManager.GetUserId(User)!;
            var line = await _context.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
            if (line == null)
            {
                line = new CartItem { UserId = userId, ProductId = productId };
                _context.CartItems.Add(line);
            }
            line.OptionText = optionText;
            line.UnitPrice = unitPrice;
            line.Quantity = (short)quantity;

            await _context.SaveChangesAsync();

            TempData["Msg"] = product.Name + " was added to your cart.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Update   (the - and + buttons)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, int quantity)
        {
            string userId = _userManager.GetUserId(User)!;

            // the line must be in THIS customer's cart
            var line = await _context.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.CartItemId == id && c.UserId == userId);

            if (line == null)
            {
                return NotFound();
            }

            if (quantity < 1) { quantity = 1; }
            if (quantity > 20) { quantity = 20; }
            if (quantity > line.Product.Stock)
            {
                TempData["Error"] = "Only " + line.Product.Stock + " of " + line.Product.Name + " left in stock.";
                return RedirectToAction(nameof(Index));
            }

            line.Quantity = (short)quantity;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove   (the bin button)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            string userId = _userManager.GetUserId(User)!;

            var line = await _context.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.CartItemId == id && c.UserId == userId);

            if (line == null)
            {
                return NotFound();
            }

            _context.CartItems.Remove(line);
            await _context.SaveChangesAsync();

            TempData["Msg"] = line.Product.Name + " was removed from your cart.";
            return RedirectToAction(nameof(Index));
        }
    }
}
