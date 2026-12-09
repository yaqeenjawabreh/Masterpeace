using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Helpers;
using MyPet.Models;

namespace MyPet.Controllers
{
    // Messages: the chat between a pet owner and their dog walker. Every chat belongs to ONE walking booking
    // (Conversations.BookingID is UNIQUE, and a CHECK allows walking bookings only).
    //   /Messages?id=1010           open the chat of walking booking 1010
    //   POST /Messages/Send/1010    send a message in it
    // The walker answers from the provider dashboard (built later).
    [Authorize(Roles = "Owner")]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MessagesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Messages?id=1010
        public async Task<IActionResult> Index(int? id)
        {
            string userId = _userManager.GetUserId(User)!;

            // the customer's walking bookings, each with its chat (if it has one) and the chat's messages
            var walks = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Provider)
                .Include(b => b.Conversation)
                .ThenInclude(c => c!.Messages)
                .Where(b => b.Pet.OwnerId == userId && b.Provider.ProviderType == "Walker")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // the open chat: the one in the URL, or the newest walk
            Booking? current = null;
            if (id != null)
            {
                current = walks.FirstOrDefault(b => b.BookingId == id);
                if (current == null)
                {
                    return NotFound();          // not a walk of this customer
                }
            }
            else if (walks.Count > 0)
            {
                current = walks[0];
            }

            // opening a chat marks the walker's messages as read (the blue ticks on their side)
            if (current != null && current.Conversation != null)
            {
                bool changed = false;
                foreach (var m in current.Conversation.Messages)
                {
                    if (m.SenderUserId != null && m.SenderUserId != userId && m.ReadAt == null)
                    {
                        m.ReadAt = DateTime.Now;
                        changed = true;
                    }
                }
                if (changed)
                {
                    await _context.SaveChangesAsync();
                }
            }

            ViewBag.Current = current;
            ViewBag.UserId = userId;
            ViewBag.ChatOpened = id != null;        // on a phone: show the chat instead of the list
            return View(walks);
        }

        // POST: /Messages/Send/1010   (body = the message, photo = a photo to send, optional)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string? body, IFormFile? photo)
        {
            string userId = _userManager.GetUserId(User)!;

            // only a walking booking of the customer's own pet
            var booking = await _context.Bookings
                .Include(b => b.Conversation)
                .FirstOrDefaultAsync(b => b.BookingId == id
                    && b.Pet.OwnerId == userId
                    && b.Provider.ProviderType == "Walker");
            if (booking == null)
            {
                return NotFound();
            }
            if (booking.Status == "Cancelled")
            {
                TempData["Error"] = "This walk was cancelled, so its chat is closed.";
                return RedirectToAction(nameof(Index), new { id });
            }
            // a text, or a photo (with an optional text under it)
            if (photo == null && string.IsNullOrWhiteSpace(body))
            {
                TempData["Error"] = "Write a message or choose a photo.";
                return RedirectToAction(nameof(Index), new { id });
            }
            if (body != null && body.Length > 1000)
            {
                TempData["Error"] = "A message can be up to 1000 characters.";
                return RedirectToAction(nameof(Index), new { id });
            }
            if (photo != null && ImageHelper.Check(photo) != null)
            {
                TempData["Error"] = ImageHelper.Check(photo);
                return RedirectToAction(nameof(Index), new { id });
            }

            // the first message of a walk opens its chat (one Conversation per booking)
            if (booking.Conversation == null)
            {
                booking.Conversation = new Conversation
                {
                    BookingId = booking.BookingId,
                    CreatedAt = DateTime.Now
                };
            }

            // SenderUserId from the signed-in user, never from the form
            var message = new Message
            {
                SenderUserId = userId,
                Kind = "Text",
                Body = string.IsNullOrWhiteSpace(body) ? null : body.Trim(),
                SentAt = DateTime.Now
            };
            if (photo != null)
            {
                // a Photo message: the photo is saved in the Images table (CK_Messages_Kind needs its ImageID)
                message.Kind = "Photo";
                message.Image = await ImageHelper.ToImageAsync(photo);
            }
            booking.Conversation.Messages.Add(message);
            await _context.SaveChangesAsync();          // saves the new chat (if any) and the message together

            return RedirectToAction(nameof(Index), new { id });
        }
    }
}
