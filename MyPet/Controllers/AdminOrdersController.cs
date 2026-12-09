using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The shop's orders. The status moves forward only: Processing -> Shipped -> Delivered.
    // Cancel is possible while the order is Processing (not shipped yet): the trigger trg_Orders_Cancelled
    // puts the items back in stock, and a card payment goes back to the card.
    [Authorize(Roles = "Admin")]
    public class AdminOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminOrders?status=Processing&q=sara
        public async Task<IActionResult> Index(string? status, string? q)
        {
            IQueryable<Order> query = _context.Orders.Include(o => o.OrderItems);

            if (status == "Processing" || status == "Shipped" || status == "Delivered" || status == "Cancelled")
            {
                query = query.Where(o => o.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                // the order number, or the customer's name or phone
                query = query.Where(o => o.OrderId.ToString() == q || o.CustomerName.Contains(q) || o.Phone.Contains(q));
            }

            ViewBag.Status = status;
            ViewBag.Q = q;
            ViewBag.ToShip = await _context.Orders.CountAsync(o => o.Status == "Processing");
            return View(await query.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        // GET: /AdminOrders/Details/5004
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Governorate)
                .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }

        // POST: /AdminOrders/UpdateStatus/5004   (status = Shipped, Delivered or Cancelled)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            // the only moves allowed
            bool allowed = (order.Status == "Processing" && status == "Shipped")
                        || (order.Status == "Shipped" && status == "Delivered")
                        || (order.Status == "Processing" && status == "Cancelled");
            if (!allowed)
            {
                TempData["Error"] = "Order #" + id + " is " + order.Status + ": it can't become " + status + ".";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = status;
            await _context.SaveChangesAsync();          // Cancelled: the trigger puts the items back in stock

            if (status == "Cancelled")
            {
                TempData["Msg"] = "Order #" + id + " is cancelled and its items are back in stock."
                                + (order.PaymentMethod == "Card" ? " " + (order.Total ?? 0).ToString("0.00") + " JD goes back to the card ending " + order.CardLast4 + "." : "");
            }
            else
            {
                TempData["Msg"] = "Order #" + id + " is " + status.ToLower() + ". The customer sees it on My orders.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
