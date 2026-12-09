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
    // Checkout: the cart becomes an order (Orders + OrderItems). Payment is simulated:
    // the card is only checked, and the order keeps just its last 4 digits (never the number or the CVV).
    [Authorize(Roles = "Owner")]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CheckoutController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Checkout
        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User)!;
            var items = await GetCartAsync(userId);
            if (items.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // fill the form with what we already know about the customer
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.UserProfiles.FindAsync(userId);
            var model = new CheckoutViewModel
            {
                CustomerName = profile?.FullName ?? "",
                Phone = user?.PhoneNumber ?? "",
                GovernorateId = profile?.GovernorateId
            };

            await FillViewBagAsync(items);
            return View(model);
        }

        // POST: /Checkout   ("Place Order")
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            string userId = _userManager.GetUserId(User)!;
            var items = await GetCartAsync(userId);
            if (items.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // 1) the payment: the card fields are checked only when paying by card
            string cardDigits = "";
            if (model.PaymentMethod == "Card")
            {
                cardDigits = (model.CardNumber ?? "").Replace(" ", "");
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
            }
            else if (model.PaymentMethod != "Cash")
            {
                ModelState.AddModelError("PaymentMethod", "Choose a payment method.");
            }

            // 2) the promo code: PET10 is the only one (the trigger takes the 10% off)
            string? promo = null;
            if (!string.IsNullOrWhiteSpace(model.PromoCode))
            {
                promo = model.PromoCode.Trim().ToUpper();
                if (promo != "PET10")
                {
                    ModelState.AddModelError("PromoCode", "This promo code is not valid.");
                }
            }

            // 3) everything is still in stock
            foreach (var item in items)
            {
                if (item.Product.Status != "Active" || item.Quantity > item.Product.Stock)
                {
                    ModelState.AddModelError("", item.Product.Name + ": only " + item.Product.Stock + " left. Please change the quantity in your cart.");
                }
            }

            if (!ModelState.IsValid)
            {
                await FillViewBagAsync(items);
                return View(model);
            }

            // 4) the order and its lines. Subtotal, Discount and ShippingFee are filled by the database trigger,
            //    which also takes the products out of stock.
            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.Now,
                CustomerName = model.CustomerName,
                Phone = model.Phone,
                Address = model.Address,
                GovernorateId = model.GovernorateId!.Value,
                PostalCode = model.PostalCode,
                PaymentMethod = model.PaymentMethod,
                CardLast4 = model.PaymentMethod == "Card" ? cardDigits.Substring(12) : null,   // only the last 4 digits
                PromoCode = promo,
                Status = "Processing"
            };
            foreach (var item in items)
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    OptionText = item.OptionText
                });
            }
            _context.Orders.Add(order);

            // 5) the cart is empty now
            _context.CartItems.RemoveRange(items);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Confirmation), new { id = order.OrderId });
        }

        // GET: /Checkout/Confirmation/5001
        public async Task<IActionResult> Confirmation(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            string userId = _userManager.GetUserId(User)!;
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);   // only the customer's own order

            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }

        // the signed-in customer's cart, with the products
        private async Task<List<CartItem>> GetCartAsync(string userId)
        {
            return await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.AddedAt)
                .ToListAsync();
        }

        // what the page needs besides the form: the cart lines and the cities for the drop-down
        private async Task FillViewBagAsync(List<CartItem> items)
        {
            ViewBag.Items = items;
            ViewBag.Governorates = await _context.Governorates
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem { Value = g.GovernorateId.ToString(), Text = g.Name })
                .ToListAsync();
        }

        // "MM/YY", e.g. "08/28": a real month, and the card works until the end of that month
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
